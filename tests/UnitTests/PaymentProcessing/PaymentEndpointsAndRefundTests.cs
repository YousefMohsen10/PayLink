using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using PayLink.Api.Endpoints;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using Xunit;
using Harness = PayLink.UnitTests.PaymentProcessing.PaymentStateMachineAndIdempotencyTests.OrchestratorTestHarness;

namespace PayLink.UnitTests.PaymentProcessing;

public sealed class PaymentEndpointsAndRefundTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Payments_and_support_endpoints_enforce_ownership_roles_and_full_timeline()
    {
        var harness = new Harness(NowUtc);
        var audit = new RecordingAuditLogger();
        var queryService = new PaymentQueryAndRefundService(
            harness.Repo,
            harness.Wallet,
            new PaymentStateMachineAndIdempotencyTests.FixedClock(NowUtc),
            audit);

        var ownerId = Guid.NewGuid();
        var otherCustomerId = Guid.NewGuid();
        var supportId = Guid.NewGuid();

        var ownerCtx = CreateHttpContext(ownerId, "Customer", idempotencyKey: "ep-pay-001");
        var payRes = await PaymentsEndpoints.PayBillAsync(
            ownerCtx,
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M1" }),
            harness.Orchestrator,
            CancellationToken.None);

        var payJson = Assert.IsType<JsonHttpResult<PaymentResponseDto>>(payRes);
        Assert.Equal(StatusCodes.Status200OK, payJson.StatusCode);
        var reference = payJson.Value!.PaymentReference;

        // Owner can view own payment
        var ownerLookup = await PaymentsEndpoints.GetPaymentByReferenceAsync(reference, ownerCtx, queryService, CancellationToken.None);
        Assert.IsType<Ok<PaymentResponseDto>>(ownerLookup);

        // Other customer gets 403 Forbidden
        var otherCtx = CreateHttpContext(otherCustomerId, "Customer");
        var forbiddenLookup = await PaymentsEndpoints.GetPaymentByReferenceAsync(reference, otherCtx, queryService, CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeHttpResult>(forbiddenLookup).StatusCode);

        // Customer cannot call Support timeline endpoint
        var forbiddenSupport = await SupportEndpoints.GetSupportPaymentTimelineAsync(reference, otherCtx, queryService, CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeHttpResult>(forbiddenSupport).StatusCode);

        // Support sees full state history timeline (FR-20)
        var supportCtx = CreateHttpContext(supportId, "Support");
        var timelineRes = await SupportEndpoints.GetSupportPaymentTimelineAsync(reference, supportCtx, queryService, CancellationToken.None);
        var timelineOk = Assert.IsType<Ok<SupportPaymentTimelineDto>>(timelineRes);
        Assert.Equal(4, timelineOk.Value!.StateHistory.Count);
        Assert.Equal("Initiated", timelineOk.Value.StateHistory[0].NewState);
        Assert.Equal("Completed", timelineOk.Value.StateHistory[^1].NewState);
    }

    [Fact]
    public async Task FR27_post_completion_refund_request_credits_wallet_and_preserves_terminal_Completed_state()
    {
        var harness = new Harness(NowUtc);
        var audit = new RecordingAuditLogger();
        var queryService = new PaymentQueryAndRefundService(
            harness.Repo,
            harness.Wallet,
            new PaymentStateMachineAndIdempotencyTests.FixedClock(NowUtc),
            audit);

        var customerId = Guid.NewGuid();
        var supportId = Guid.NewGuid();

        var completed = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M7" }),
            customerId,
            "Customer",
            "key-fr27-1");

        var reference = completed.Payment!.PaymentReference;
        var customerCtx = CreateHttpContext(customerId, "Customer");

        // Customer submits refund request on Completed payment
        var createRes = await PaymentsEndpoints.CreateRefundRequestAsync(
            reference,
            customerCtx,
            new CreateRefundRequestPayload("Biller misapplied meter credit"),
            queryService,
            CancellationToken.None);

        var created = Assert.IsType<Created<RefundRequestDto>>(createRes);
        Assert.Equal("Pending", created.Value!.Status);
        Assert.Equal(352.50m, created.Value.Amount);

        // Duplicate refund request is blocked with 409 Conflict
        var dupRes = await PaymentsEndpoints.CreateRefundRequestAsync(
            reference,
            customerCtx,
            new CreateRefundRequestPayload("Second request"),
            queryService,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsType<ProblemHttpResult>(dupRes).StatusCode);

        // Support approves refund request -> compensating wallet credit + audit + Payment stays Completed!
        var supportCtx = CreateHttpContext(supportId, "Support");
        var approveRes = await SupportEndpoints.ReviewRefundRequestAsync(
            created.Value.RefundRequestId,
            supportCtx,
            new ReviewRefundRequestPayload(true, "Verified with ElectroCo dispute team"),
            queryService,
            CancellationToken.None);

        var approved = Assert.IsType<Ok<RefundRequestDto>>(approveRes);
        Assert.Equal("Approved", approved.Value!.Status);
        Assert.Equal(1, harness.Wallet.CreditRefundCalls);

        // Crucial AM-08 invariant: Original payment remains strictly terminal Completed!
        var storedPayment = await harness.Repo.GetByReferenceAsync(reference);
        Assert.Equal(PaymentState.Completed, storedPayment!.State);

        Assert.Contains(audit.Entries, e => e.Action == "RefundRequestSubmitted");
        Assert.Contains(audit.Entries, e => e.Action == "RefundRequestApproved" && e.ActorId == supportId);
    }

    [Fact]
    public async Task Pay_endpoint_returns_409_when_idempotency_key_reused_with_mismatched_payload()
    {
        var harness = new Harness(NowUtc);
        var customerId = Guid.NewGuid();
        var ctx = CreateHttpContext(customerId, "Customer", idempotencyKey: "ep-conflict-1");

        var first = await PaymentsEndpoints.PayBillAsync(
            ctx,
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 350.00m, new Dictionary<string, string> { ["meterNumber"] = "M1" }),
            harness.Orchestrator,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsType<JsonHttpResult<PaymentResponseDto>>(first).StatusCode);

        var mismatch = await PaymentsEndpoints.PayBillAsync(
            ctx,
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 400.00m, new Dictionary<string, string> { ["meterNumber"] = "M1" }),
            harness.Orchestrator,
            CancellationToken.None);

        var problem = Assert.IsType<ProblemHttpResult>(mismatch);
        Assert.Equal(StatusCodes.Status409Conflict, problem.StatusCode);
    }

    private static DefaultHttpContext CreateHttpContext(Guid userId, string role, string? idempotencyKey = null)
    {
        var ctx = new DefaultHttpContext();
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "TestAuth"));

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            ctx.Request.Headers[PaymentsEndpoints.IdempotencyKeyHeader] = idempotencyKey;
        }

        return ctx;
    }

    private sealed class RecordingAuditLogger : IAuditLogger
    {
        public List<AuditEntry> Entries { get; } = [];

        public Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }
}
