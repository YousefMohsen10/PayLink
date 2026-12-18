namespace PayLink.Modules.Reconciliation.Domain.Entities;

public enum PaymentOutcomeStatus { Completed, FailedRefunded }

/// <summary>A durable copy of a payment outcome fact used when comparing later biller settlements.</summary>
public sealed record PaymentOutcomeProjection(
    Guid EventId,
    Guid PaymentId,
    Guid AccountId,
    string PaymentReference,
    string BillerName,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    PaymentOutcomeStatus Outcome,
    DateTimeOffset OccurredAtUtc);
