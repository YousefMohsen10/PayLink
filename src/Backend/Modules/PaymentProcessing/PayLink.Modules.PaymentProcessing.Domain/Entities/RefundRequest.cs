using PayLink.Modules.PaymentProcessing.Domain.Enums;

namespace PayLink.Modules.PaymentProcessing.Domain.Entities;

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
        => throw new NotImplementedException();

    public void Approve(Guid reviewerId, string reviewNote, DateTimeOffset processedAtUtc)
        => throw new NotImplementedException();

    public void Reject(Guid reviewerId, string reviewNote, DateTimeOffset processedAtUtc)
        => throw new NotImplementedException();
}
