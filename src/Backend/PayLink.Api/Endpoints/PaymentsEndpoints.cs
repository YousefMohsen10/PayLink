using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Api.Endpoints;

public sealed record CreateRefundRequestPayload(string Reason);

public static class PaymentsEndpoints
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/payments")
            .WithTags("Payments");

        group.MapPost("/inquiry", InquireBillAsync)
            .WithName("InquireBill");

        group.MapPost("/", PayBillAsync)
            .WithName("PayBill");

        group.MapGet("/{reference}", GetPaymentByReferenceAsync)
            .WithName("GetPaymentByReference");

        group.MapPost("/{reference}/refund-requests", CreateRefundRequestAsync)
            .WithName("CreateRefundRequest");

        return endpoints;
    }

    public static async Task<IResult> InquireBillAsync(
        HttpContext httpContext,
        BillInquiryCommand command,
        PaymentOrchestratorService orchestrator,
        CancellationToken cancellationToken)
    {
        if (!IsPayer(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var result = await orchestrator.InquireBillAsync(command, cancellationToken);
            return Results.Ok(result);
        }
        catch (PaymentDomainException ex)
        {
            var status = ex.ErrorCode switch
            {
                "INVALID_BILLER_INPUTS" => StatusCodes.Status400BadRequest,
                "BILL_NOT_FOUND" => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status422UnprocessableEntity
            };
            return Results.Problem(title: ex.ErrorCode, detail: ex.Message, statusCode: status);
        }
    }

    public static async Task<IResult> PayBillAsync(
        HttpContext httpContext,
        PayBillCommand command,
        PaymentOrchestratorService orchestrator,
        CancellationToken cancellationToken,
        [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey = null)
    {
        if (!IsPayer(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var payerAccountId = ResolveAccountId(httpContext.User);
        if (payerAccountId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        var role = ResolveRole(httpContext.User, "Customer");

        // Minimal API binds [FromHeader] in HTTP requests. Resolve it explicitly as well
        // so direct endpoint invocations (unit tests and internal callers) honor the request header.
        idempotencyKey ??= httpContext.Request.Headers[IdempotencyKeyHeader].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Results.Problem(
                title: "IDEMPOTENCY_KEY_REQUIRED",
                detail: "Idempotency-Key header is required.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var execution = await orchestrator.PayBillAsync(command, payerAccountId, role, idempotencyKey, cancellationToken);

        if (execution.Payment is not null && execution.HttpStatusCode is StatusCodes.Status200OK or StatusCodes.Status202Accepted)
        {
            return Results.Json(execution.Payment, statusCode: execution.HttpStatusCode);
        }

        if (execution.Payment is not null)
        {
            return Results.Json(
                new
                {
                    code = execution.ErrorCode,
                    message = execution.ErrorMessage,
                    payment = execution.Payment
                },
                statusCode: execution.HttpStatusCode);
        }

        return Results.Problem(
            title: execution.ErrorCode ?? "PAYMENT_FAILED",
            detail: execution.ErrorMessage ?? "Payment could not be processed.",
            statusCode: execution.HttpStatusCode);
    }

    public static async Task<IResult> GetPaymentByReferenceAsync(
        string reference,
        HttpContext httpContext,
        PaymentQueryAndRefundService queryService,
        CancellationToken cancellationToken)
    {
        var requesterId = ResolveAccountId(httpContext.User);
        if (requesterId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        var role = ResolveRole(httpContext.User, "Customer");
        var (payment, isForbidden) = await queryService.GetByReferenceAsync(reference, requesterId, role, cancellationToken);

        if (isForbidden)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        return payment is null ? Results.NotFound() : Results.Ok(payment);
    }

    public static async Task<IResult> CreateRefundRequestAsync(
        string reference,
        HttpContext httpContext,
        CreateRefundRequestPayload payload,
        PaymentQueryAndRefundService queryService,
        CancellationToken cancellationToken)
    {
        if (!IsPayer(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var requesterId = ResolveAccountId(httpContext.User);
        if (requesterId == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        try
        {
            var created = await queryService.CreateRefundRequestAsync(reference, requesterId, payload.Reason, cancellationToken);
            return Results.Created($"/api/support/refund-requests/{created.RefundRequestId}", created);
        }
        catch (PaymentDomainException ex)
        {
            var status = ex.ErrorCode switch
            {
                "PAYMENT_NOT_FOUND" => StatusCodes.Status404NotFound,
                "FORBIDDEN_PAYMENT_ACCESS" => StatusCodes.Status403Forbidden,
                "REFUND_REQUEST_ALREADY_EXISTS" => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            return Results.Problem(title: ex.ErrorCode, detail: ex.Message, statusCode: status);
        }
    }

    private static bool IsPayer(ClaimsPrincipal user) =>
        user.IsInRole("Customer") || user.IsInRole("Agent");

    private static Guid ResolveAccountId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }

    private static string ResolveRole(ClaimsPrincipal user, string fallback) =>
        user.FindFirstValue(ClaimTypes.Role) ?? fallback;
}
