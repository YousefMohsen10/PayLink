namespace PayLink.BuildingBlocks.Application.Contracts.Events;

/// <summary>
/// Integration event published when a failed payment's held funds are released back to available balance.
/// </summary>
public sealed record PaymentFailedRefundedIntegrationEvent(
    Guid EventId,
    Guid PaymentId,
    string Reference,
    Guid PayerAccountId,
    string BillerCode,
    string FailureReason,
    DateTimeOffset RefundedAtUtc) : IIntegrationEvent
{
    public DateTimeOffset OccurredAtUtc => RefundedAtUtc;
}
