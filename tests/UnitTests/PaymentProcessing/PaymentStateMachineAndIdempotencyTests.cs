using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;
using Xunit;

namespace PayLink.UnitTests.PaymentProcessing;

public sealed class PaymentStateMachineAndIdempotencyTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Happy_path_executes_legal_transitions_and_records_append_only_state_history()
    {
        var payment = CreateInitiatedPayment();

        Assert.Equal(PaymentState.Initiated, payment.State);
        Assert.False(payment.IsTerminal);
        Assert.Single(payment.StateHistory);

        payment.HoldFunds(NowUtc.AddSeconds(1));
        Assert.Equal(PaymentState.FundsHeld, payment.State);

        payment.SendToBiller(NowUtc.AddSeconds(2));
        Assert.Equal(PaymentState.SentToBiller, payment.State);

        payment.Complete("ELEC-9988", NowUtc.AddSeconds(3));
        Assert.Equal(PaymentState.Completed, payment.State);
        Assert.True(payment.IsTerminal);
        Assert.Equal("ELEC-9988", payment.BillerTransactionReference);
        Assert.Equal(4, payment.StateHistory.Count);
    }

    [Fact]
    public void Rejection_path_transitions_initiated_to_terminal_rejected()
    {
        var payment = CreateInitiatedPayment();

        payment.Reject("INSUFFICIENT_FUNDS", NowUtc.AddSeconds(1));

        Assert.Equal(PaymentState.Rejected, payment.State);
        Assert.True(payment.IsTerminal);
        Assert.Equal("INSUFFICIENT_FUNDS", payment.FailureReason);
        Assert.Throws<InvalidPaymentTransitionException>(() => payment.HoldFunds(NowUtc.AddSeconds(2)));
    }

    [Fact]
    public void Failure_and_unknown_resolution_paths_cover_all_remaining_legal_transitions()
    {
        // SentToBiller -> Failed -> Refunded
        var refused = CreateInitiatedPayment();
        refused.HoldFunds(NowUtc.AddSeconds(1));
        refused.SendToBiller(NowUtc.AddSeconds(2));
        refused.Fail("AQUA_OVERPAYMENT", NowUtc.AddSeconds(3));
        Assert.Equal(PaymentState.Failed, refused.State);
        refused.Refund(NowUtc.AddSeconds(4));
        Assert.Equal(PaymentState.Refunded, refused.State);
        Assert.True(refused.IsTerminal);

        // SentToBiller -> Unknown -> Completed
        var delayedSuccess = CreateInitiatedPayment();
        delayedSuccess.HoldFunds(NowUtc.AddSeconds(1));
        delayedSuccess.SendToBiller(NowUtc.AddSeconds(2));
        delayedSuccess.MarkUnknown("10s live biller timeout", NowUtc.AddSeconds(12));
        Assert.Equal(PaymentState.Unknown, delayedSuccess.State);
        delayedSuccess.Complete("ELEC-LATE-1", NowUtc.AddMinutes(1));
        Assert.Equal(PaymentState.Completed, delayedSuccess.State);

        // SentToBiller -> Unknown -> Failed -> Refunded
        var delayedFailure = CreateInitiatedPayment();
        delayedFailure.HoldFunds(NowUtc.AddSeconds(1));
        delayedFailure.SendToBiller(NowUtc.AddSeconds(2));
        delayedFailure.MarkUnknown("10s live biller timeout", NowUtc.AddSeconds(12));
        delayedFailure.Fail("Confirmed absent in nightly settlement", NowUtc.AddHours(6));
        delayedFailure.Refund(NowUtc.AddHours(6).AddSeconds(1));
        Assert.Equal(PaymentState.Refunded, delayedFailure.State);
    }

    [Fact]
    public void Unknown_state_never_allows_direct_auto_refund_and_illegal_shortcuts_throw()
    {
        // Initiated cannot jump straight to SentToBiller or Completed
        var initiated = CreateInitiatedPayment();
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.SendToBiller(NowUtc));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Complete("X", NowUtc));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Refund(NowUtc));

        // FundsHeld cannot skip SentToBiller
        initiated.HoldFunds(NowUtc.AddSeconds(1));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Complete("X", NowUtc));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Refund(NowUtc));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Reject("No", NowUtc));

        // Unknown MUST NOT auto-refund directly (Unknown -> Refunded is illegal!)
        initiated.SendToBiller(NowUtc.AddSeconds(2));
        initiated.MarkUnknown("Timeout", NowUtc.AddSeconds(12));
        var unknownRefundEx = Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Refund(NowUtc.AddSeconds(15)));
        Assert.Equal(PaymentState.Unknown, unknownRefundEx.CurrentState);
        Assert.Equal(PaymentState.Refunded, unknownRefundEx.AttemptedState);

        // Completed is strictly terminal (Completed -> Failed / Refunded illegal)
        initiated.Complete("ELEC-1", NowUtc.AddMinutes(1));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Fail("Late failure", NowUtc.AddMinutes(2)));
        Assert.Throws<InvalidPaymentTransitionException>(() => initiated.Refund(NowUtc.AddMinutes(2)));
    }

    [Fact]
    public void TopUpNet_async_accepted_ack_keeps_payment_in_SentToBiller_without_9th_state()
    {
        var payment = CreateInitiatedPayment();
        payment.HoldFunds(NowUtc.AddSeconds(1));
        payment.SendToBiller(NowUtc.AddSeconds(2));

        payment.RecordExternalAck("TOPUP-ACK-77", NowUtc.AddSeconds(3));

        Assert.Equal(PaymentState.SentToBiller, payment.State);
        Assert.True(payment.ExternalAckReceived);
        Assert.Equal("TOPUP-ACK-77", payment.BillerTransactionReference);
    }

    [Fact]
    public void Idempotency_record_hashes_payload_with_sha256_and_detects_mismatches()
    {
        var hash1 = IdempotencyRecord.ComputeRequestHash("ELECTROCO|ELEC-BILL|350.00|meterNumber=12345");
        var hash2 = IdempotencyRecord.ComputeRequestHash("ELECTROCO|ELEC-BILL|400.00|meterNumber=12345");

        Assert.Equal(64, hash1.Length);
        Assert.NotEqual(hash1, hash2);

        var record = new IdempotencyRecord(Guid.NewGuid(), "pay-abc-123", "POST /api/payments", hash1, NowUtc);
        Assert.True(record.MatchesRequest(hash1));
        Assert.False(record.MatchesRequest(hash2));
        Assert.False(record.IsExpired(NowUtc.AddHours(23)));
        Assert.True(record.IsExpired(NowUtc.AddHours(25)));
    }

    [Fact]
    public async Task HC1_identical_payment_replay_returns_original_result_with_single_hold_and_single_biller_call()
    {
        var harness = new OrchestratorTestHarness(NowUtc);
        var accountId = Guid.NewGuid();
        var command = new PayBillCommand(
            "ELECTROCO",
            "ELEC-BILL",
            350.00m,
            new Dictionary<string, string> { ["meterNumber"] = "MTR-1001" });

        var first = await harness.Orchestrator.PayBillAsync(command, accountId, "Customer", "pay-hc1-001");
        var replay = await harness.Orchestrator.PayBillAsync(command, accountId, "Customer", "pay-hc1-001");

        Assert.Equal(200, first.HttpStatusCode);
        Assert.False(first.IsIdempotentReplay);
        Assert.Equal("Completed", first.Payment!.State);

        Assert.Equal(200, replay.HttpStatusCode);
        Assert.True(replay.IsIdempotentReplay);
        Assert.Equal(first.Payment.PaymentId, replay.Payment!.PaymentId);
        Assert.Equal(first.Payment.PaymentReference, replay.Payment.PaymentReference);

        Assert.Equal(1, harness.Wallet.PlaceHoldCalls);
        Assert.Equal(1, harness.Wallet.CaptureHoldCalls);
        Assert.Equal(1, harness.BillerGateway.PayCalls);
    }

    [Fact]
    public async Task HC1_reusing_idempotency_key_with_different_payload_returns_409_conflict()
    {
        var harness = new OrchestratorTestHarness(NowUtc);
        var accountId = Guid.NewGuid();

        var firstCommand = new PayBillCommand(
            "ELECTROCO",
            "ELEC-BILL",
            350.00m,
            new Dictionary<string, string> { ["meterNumber"] = "MTR-1001" });
        var tamperedCommand = new PayBillCommand(
            "ELECTROCO",
            "ELEC-BILL",
            400.00m,
            new Dictionary<string, string> { ["meterNumber"] = "MTR-1001" });

        var first = await harness.Orchestrator.PayBillAsync(firstCommand, accountId, "Customer", "pay-hc1-conflict");
        var conflict = await harness.Orchestrator.PayBillAsync(tamperedCommand, accountId, "Customer", "pay-hc1-conflict");

        Assert.Equal(200, first.HttpStatusCode);
        Assert.Equal(409, conflict.HttpStatusCode);
        Assert.Equal("IDEMPOTENCY_KEY_PAYLOAD_MISMATCH", conflict.ErrorCode);
        Assert.Equal(1, harness.Wallet.PlaceHoldCalls);
        Assert.Equal(1, harness.BillerGateway.PayCalls);
    }

    private static Payment CreateInitiatedPayment() =>
        Payment.Initiate(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "ELECTROCO",
            "ELEC-BILL",
            "PLK-20261217-0001",
            350.00m,
            2.50m,
            0.00m,
            0.00m,
            NowUtc);

    internal sealed class OrchestratorTestHarness
    {
        public InMemoryPaymentRepository Repo { get; } = new();
        public StubCatalog Catalog { get; } = new();
        public StubFeeCalculator Fees { get; } = new();
        public StubFraudAssessment Fraud { get; } = new();
        public StubWalletOperations Wallet { get; } = new();
        public StubBillerGateway BillerGateway { get; } = new();
        public RecordingEventPublisher Events { get; } = new();
        public PaymentOrchestratorService Orchestrator { get; }

        public OrchestratorTestHarness(DateTimeOffset nowUtc)
        {
            Orchestrator = new PaymentOrchestratorService(
                Repo,
                Catalog,
                Fees,
                Fraud,
                Wallet,
                BillerGateway,
                Events,
                new FixedClock(nowUtc));
        }
    }

    internal sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    internal sealed class InMemoryPaymentRepository : IPaymentRepository
    {
        public List<Payment> Payments { get; } = [];
        public List<IdempotencyRecord> IdempotencyRecords { get; } = [];
        public List<RefundRequest> RefundRequests { get; } = [];

        public Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
            => Task.FromResult(Payments.FirstOrDefault(p => p.PaymentId == paymentId));

        public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default)
            => Task.FromResult(Payments.FirstOrDefault(p => string.Equals(p.PaymentReference, paymentReference, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<Payment>> GetForReconciliationAsync(DateTimeOffset startUtc, DateTimeOffset endUtcExclusive, string? billerCode, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Payment>>(Payments
                .Where(p => p.CreatedAtUtc >= startUtc && p.CreatedAtUtc < endUtcExclusive && (string.IsNullOrWhiteSpace(billerCode) || string.Equals(p.BillerCode, billerCode.Trim(), StringComparison.OrdinalIgnoreCase)))
                .OrderBy(p => p.PaymentReference)
                .ToList());

        public Task<IReadOnlyList<Payment>> GetByReferencesAsync(IReadOnlyCollection<string> paymentReferences, string billerCode, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Payment>>(Payments
                .Where(p => string.Equals(p.BillerCode, billerCode.Trim(), StringComparison.OrdinalIgnoreCase) && paymentReferences.Contains(p.PaymentReference, StringComparer.OrdinalIgnoreCase))
                .OrderBy(p => p.PaymentReference, StringComparer.OrdinalIgnoreCase)
                .ToList());

        public Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default)
        {
            Payments.Add(payment);
            return Task.CompletedTask;
        }

        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(Guid accountId, string idempotencyKey, CancellationToken cancellationToken = default)
            => Task.FromResult(IdempotencyRecords.FirstOrDefault(r => r.AccountId == accountId && r.IdempotencyKey == idempotencyKey));

        public Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
        {
            IdempotencyRecords.Add(record);
            return Task.CompletedTask;
        }

        public Task<RefundRequest?> GetRefundRequestByIdAsync(Guid refundRequestId, CancellationToken cancellationToken = default)
            => Task.FromResult(RefundRequests.FirstOrDefault(r => r.RefundRequestId == refundRequestId));

        public Task<IReadOnlyList<RefundRequest>> GetRefundRequestsByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<RefundRequest>>(RefundRequests.Where(r => r.PaymentId == paymentId).ToList());

        public Task AddRefundRequestAsync(RefundRequest refundRequest, CancellationToken cancellationToken = default)
        {
            RefundRequests.Add(refundRequest);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    internal sealed class StubCatalog : IBillerCatalog
    {
        public bool IsServiceActive { get; set; } = true;
        public bool InputsValid { get; set; } = true;

        public Task<BillerServiceDefinition?> GetActiveServiceAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(IsServiceActive
                ? new BillerServiceDefinition(billerCode.ToUpperInvariant(), serviceCode.ToUpperInvariant(), 5.00m, 10_000.00m, [])
                : null);

        public Task<InputValidationResult> ValidateInputsAsync(string billerCode, string serviceCode, IReadOnlyDictionary<string, string> inputs, CancellationToken cancellationToken = default) =>
            Task.FromResult(InputsValid
                ? InputValidationResult.Valid()
                : new InputValidationResult(false, [new InputValidationError("meterNumber", "REQUIRED", "Meter number is required.")]));
    }

    internal sealed class StubFeeCalculator : IFeeCalculator
    {
        public FeeQuote Quote { get; set; } = new(2.50m, 0.00m, 1.00m);

        public Task<FeeQuote> CalculateAsync(FeeCalculationRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(Quote);
    }

    internal sealed class StubFraudAssessment : IFraudAssessment
    {
        public FraudAssessmentResult NextResult { get; set; } = FraudAssessmentResult.Approved();

        public Task<FraudAssessmentResult> EvaluateAsync(FraudAssessmentRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(NextResult);
    }

    internal sealed class StubWalletOperations : IWalletOperations
    {
        public int PlaceHoldCalls { get; private set; }
        public int CaptureHoldCalls { get; private set; }
        public int ReleaseHoldCalls { get; private set; }
        public int CreditRefundCalls { get; private set; }
        public bool HoldSucceeds { get; set; } = true;
        public bool ReleaseSucceeds { get; set; } = true;

        public Task<WalletBalances> GetBalancesAsync(Guid accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(new WalletBalances(1000.00m, 0.00m));

        public Task<OperationResult<WalletHoldResult>> PlaceHoldAsync(WalletHoldRequest request, CancellationToken cancellationToken = default)
        {
            PlaceHoldCalls++;
            return Task.FromResult(HoldSucceeds
                ? OperationResult<WalletHoldResult>.Success(new WalletHoldResult(Guid.NewGuid(), 1000.00m - request.Amount, request.Amount))
                : OperationResult<WalletHoldResult>.Failure("INSUFFICIENT_FUNDS", "Insufficient available wallet balance."));
        }

        public Task<OperationResult> CaptureHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            CaptureHoldCalls++;
            return Task.FromResult(OperationResult.Success());
        }

        public Task<OperationResult> ReleaseHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            ReleaseHoldCalls++;
            return Task.FromResult(ReleaseSucceeds
                ? OperationResult.Success()
                : OperationResult.Failure("HOLD_RELEASE_FAILED", "Unable to release hold."));
        }

        public Task<OperationResult> CreditRefundAsync(WalletRefundRequest request, CancellationToken cancellationToken = default)
        {
            CreditRefundCalls++;
            return Task.FromResult(OperationResult.Success());
        }
    }

    internal sealed class StubBillerGateway : IBillerGateway
    {
        public int PayCalls { get; private set; }
        public int InquireCalls { get; private set; }
        public OperationResult<BillerInquiryResult> NextInquiry { get; set; } =
            OperationResult<BillerInquiryResult>.Success(new BillerInquiryResult(350.00m, "EGP", "Ahmed Ali", "BILL-1001"));
        public OperationResult<BillerPaymentResult> NextPayment { get; set; } =
            OperationResult<BillerPaymentResult>.Success(new BillerPaymentResult(BillerPaymentStatus.Completed, "ELEC-TX-001", "Confirmed"));

        public Task<OperationResult<BillerInquiryResult>> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
        {
            InquireCalls++;
            return Task.FromResult(NextInquiry);
        }

        public Task<OperationResult<BillerPaymentResult>> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
        {
            PayCalls++;
            return Task.FromResult(NextPayment);
        }

        public Task<OperationResult<BillerPaymentStatus>> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(OperationResult<BillerPaymentStatus>.Success(BillerPaymentStatus.Completed));
    }

    internal sealed class RecordingEventPublisher : IIntegrationEventPublisher
    {
        public List<IIntegrationEvent> Events { get; } = [];
        public bool ThrowOnPublish { get; set; }

        public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
            where TEvent : IIntegrationEvent
        {
            if (ThrowOnPublish)
            {
                throw new InvalidOperationException("Notification broker down");
            }

            Events.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }
}
