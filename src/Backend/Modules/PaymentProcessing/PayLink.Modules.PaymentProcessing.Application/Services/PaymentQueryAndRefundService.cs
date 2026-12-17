using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Modules.PaymentProcessing.Application.Services;

/// <summary>
/// Handles payment lookup (FR-9/FR-11), Support full-timeline search (FR-20),
/// and post-completion RefundRequest workflows (FR-27 / AM-08) without mutating terminal Completed state.
/// </summary>
public sealed class PaymentQueryAndRefundService(
    IPaymentRepository repository,
    IWalletOperations walletOperations,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public async Task<(PaymentResponseDto? Payment, bool IsForbidden)> GetByReferenceAsync(
        string paymentReference,
        Guid requesterAccountId,
        string requesterRole,
        CancellationToken cancellationToken = default)
    {
        var payment = await repository.GetByReferenceAsync(paymentReference, cancellationToken);
        if (payment is null)
        {
            return (null, false);
        }

        var isElevated = IsSupportOrAdmin(requesterRole);
        if (!isElevated && payment.PayerAccountId != requesterAccountId)
        {
            return (null, true);
        }

        return (PaymentOrchestratorService.MapPayment(payment), false);
    }

    public async Task<SupportPaymentTimelineDto?> GetSupportTimelineAsync(
        string paymentReference,
        CancellationToken cancellationToken = default)
    {
        var payment = await repository.GetByReferenceAsync(paymentReference, cancellationToken);
        if (payment is null)
        {
            return null;
        }

        var refunds = await repository.GetRefundRequestsByPaymentIdAsync(payment.PaymentId, cancellationToken);

        return new SupportPaymentTimelineDto(
            PaymentOrchestratorService.MapPayment(payment),
            payment.StateHistory
                .OrderBy(h => h.ChangedAtUtc)
                .Select(h => new PaymentHistoryItemDto(
                    h.HistoryId,
                    h.PreviousState?.ToString(),
                    h.NewState.ToString(),
                    h.Reason,
                    h.ActorId,
                    h.ActorType,
                    h.ChangedAtUtc))
                .ToList(),
            refunds.OrderBy(r => r.CreatedAtUtc).Select(MapRefund).ToList());
    }

    public async Task<RefundRequestDto> CreateRefundRequestAsync(
        string paymentReference,
        Guid requesterAccountId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var payment = await repository.GetByReferenceAsync(paymentReference, cancellationToken)
            ?? throw new PaymentDomainException("PAYMENT_NOT_FOUND", $"Payment '{paymentReference}' was not found.");

        if (payment.PayerAccountId != requesterAccountId)
        {
            throw new PaymentDomainException("FORBIDDEN_PAYMENT_ACCESS", "Customers may only request refunds for their own payments.");
        }

        var existingRequests = await repository.GetRefundRequestsByPaymentIdAsync(payment.PaymentId, cancellationToken);
        if (existingRequests.Any(r => r.Status is RefundRequestStatus.Pending or RefundRequestStatus.Approved))
        {
            throw new PaymentDomainException(
                "REFUND_REQUEST_ALREADY_EXISTS",
                $"A pending or approved refund request already exists for payment '{paymentReference}'.");
        }

        var nowUtc = dateTimeProvider.UtcNow;
        var refundRequest = RefundRequest.CreateForCompletedPayment(payment, requesterAccountId, reason, nowUtc);
        await repository.AddRefundRequestAsync(refundRequest, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    requesterAccountId,
                    "Customer",
                    "RefundRequestSubmitted",
                    "RefundRequest",
                    refundRequest.RefundRequestId.ToString(),
                    null,
                    $"{{\"paymentReference\":\"{payment.PaymentReference}\",\"amount\":{refundRequest.Amount:F2},\"reason\":\"{refundRequest.Reason}\"}}",
                    nowUtc),
                cancellationToken);
        }

        return MapRefund(refundRequest);
    }

    public async Task<RefundRequestDto> ReviewRefundRequestAsync(
        Guid refundRequestId,
        bool approve,
        string reviewNote,
        Guid reviewerAccountId,
        string reviewerRole,
        CancellationToken cancellationToken = default)
    {
        var refundRequest = await repository.GetRefundRequestByIdAsync(refundRequestId, cancellationToken)
            ?? throw new PaymentDomainException("REFUND_REQUEST_NOT_FOUND", $"Refund request '{refundRequestId}' was not found.");

        var payment = await repository.GetByIdAsync(refundRequest.PaymentId, cancellationToken)
            ?? throw new PaymentDomainException("PAYMENT_NOT_FOUND", $"Payment '{refundRequest.PaymentId}' was not found.");

        var nowUtc = dateTimeProvider.UtcNow;
        var beforeStatus = refundRequest.Status.ToString();

        if (approve)
        {
            // AM-08: Compensating credit ledger entry WITHOUT mutating terminal Completed payment state!
            var creditResult = await walletOperations.CreditRefundAsync(
                new WalletRefundRequest(
                    refundRequest.RefundRequestId,
                    payment.PayerAccountId,
                    refundRequest.Amount,
                    reviewNote),
                cancellationToken);

            if (!creditResult.Succeeded)
            {
                throw new PaymentDomainException(
                    creditResult.FailureCode ?? "REFUND_CREDIT_FAILED",
                    creditResult.FailureMessage ?? "Unable to credit compensating refund to wallet.");
            }

            refundRequest.Approve(reviewerAccountId, reviewNote, nowUtc);
        }
        else
        {
            refundRequest.Reject(reviewerAccountId, reviewNote, nowUtc);
        }

        await repository.SaveChangesAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    reviewerAccountId,
                    string.IsNullOrWhiteSpace(reviewerRole) ? "Support" : reviewerRole,
                    approve ? "RefundRequestApproved" : "RefundRequestRejected",
                    "RefundRequest",
                    refundRequest.RefundRequestId.ToString(),
                    beforeStatus,
                    $"{{\"status\":\"{refundRequest.Status}\",\"paymentReference\":\"{payment.PaymentReference}\",\"paymentState\":\"{payment.State}\",\"reviewNote\":\"{refundRequest.ReviewNote}\"}}",
                    nowUtc),
                cancellationToken);
        }

        return MapRefund(refundRequest);
    }

    private static bool IsSupportOrAdmin(string role) =>
        string.Equals(role, "Support", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "SupportEmployee", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "Administrator", StringComparison.OrdinalIgnoreCase);

    private static RefundRequestDto MapRefund(RefundRequest r) =>
        new(
            r.RefundRequestId,
            r.PaymentId,
            r.RequestedByAccountId,
            r.ReviewedByAccountId,
            r.Amount,
            r.CurrencyCode,
            r.Reason,
            r.ReviewNote,
            r.Status.ToString(),
            r.CreatedAtUtc,
            r.ProcessedAtUtc);
}
