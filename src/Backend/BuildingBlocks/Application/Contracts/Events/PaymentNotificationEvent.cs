namespace PayLink.BuildingBlocks.Application.Contracts.Events;

public enum PaymentNotificationEventType
{
    Completed,
    FailedRefunded
}

/// <summary>Public payment fact consumed by Notifications without a module reference.</summary>
public sealed record PaymentNotificationEvent(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    Guid PaymentId,
    Guid AccountId,
    string PaymentReference,
    string BillerName,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    PaymentNotificationEventType EventType,
    string? Reason = null) : IIntegrationEvent;
