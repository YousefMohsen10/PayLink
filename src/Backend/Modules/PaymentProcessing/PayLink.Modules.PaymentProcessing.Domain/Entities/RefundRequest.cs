using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Domain.Exceptions;

namespace PayLink.Modules.PaymentProcessing.Domain.Entities;

/// <summary>
/// Separate post-completion refund workflow (FR-27, AM-08) preserving terminal Completed payment immutability.
/// </summary>
public sealed class RefundRequest
{
    public Guid RefundRequestId { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid RequestedByAccountId { get; private set; }
    public Guid? ReviewedByAccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public string Reason { get; private set; } = string.Empty;
    public string? ReviewNote { get; private set; }
    public RefundRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    private RefundRequest()
    {
    }

    public static RefundRequest CreateForCompletedPayment(
        Payment payment,
        Guid requestedByAccountId,
        string reason,
        DateTimeOffset createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(payment);

        if (payment.State != PaymentState.Completed)
        {
            throw new PaymentDomainException(
                "PAYMENT_NOT_COMPLETED",
                $"Post-completion refund requests are only allowed for Completed payments (current state: '{payment.State}').");
        }

        if (requestedByAccountId == Guid.Empty)
        {
            throw new PaymentDomainException("INVALID_ACCOUNT_ID", "Requester account ID is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new PaymentDomainException("REFUND_REASON_REQUIRED", "A reason is required when requesting a refund.");
        }

        return new RefundRequest
        {
            RefundRequestId = Guid.NewGuid(),
            PaymentId = payment.PaymentId,
            RequestedByAccountId = requestedByAccountId,
            Amount = payment.TotalAmount,
            CurrencyCode = payment.CurrencyCode,
            Reason = reason.Trim(),
            Status = RefundRequestStatus.Pending,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void Approve(Guid reviewerId, string reviewNote, DateTimeOffset processedAtUtc)
    {
        EnsurePendingAndValidReview(reviewerId, reviewNote);
        ReviewedByAccountId = reviewerId;
        ReviewNote = reviewNote.Trim();
        Status = RefundRequestStatus.Approved;
        ProcessedAtUtc = processedAtUtc;
    }

    public void Reject(Guid reviewerId, string reviewNote, DateTimeOffset processedAtUtc)
    {
        EnsurePendingAndValidReview(reviewerId, reviewNote);
        ReviewedByAccountId = reviewerId;
        ReviewNote = reviewNote.Trim();
        Status = RefundRequestStatus.Rejected;
        ProcessedAtUtc = processedAtUtc;
    }

    private void EnsurePendingAndValidReview(Guid reviewerId, string reviewNote)
    {
        if (Status != RefundRequestStatus.Pending)
        {
            throw new PaymentDomainException(
                "REFUND_REQUEST_ALREADY_PROCESSED",
                $"Refund request '{RefundRequestId}' has already been '{Status}'.");
        }

        if (reviewerId == Guid.Empty)
        {
            throw new PaymentDomainException("INVALID_REVIEWER_ID", "Reviewer account ID is required.");
        }

        if (string.IsNullOrWhiteSpace(reviewNote))
        {
            throw new PaymentDomainException("REVIEW_NOTE_REQUIRED", "A mandatory review note is required for refund decisions.");
        }
    }
}
