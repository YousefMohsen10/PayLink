namespace PayLink.Modules.Reconciliation.Domain.Entities;

public enum ReconciledPaymentStatus { Unknown, Completed, Failed, Refunded, Rejected, Other }

/// <summary>A read-only view; state changes must go through the PaymentProcessing module.</summary>
public sealed record PaymentSnapshot(
    Guid PaymentId,
    string BillerCode,
    string PaymentReference,
    decimal Amount,
    decimal ServiceFee,
    decimal AgentCommission,
    DateTimeOffset OccurredAtUtc,
    ReconciledPaymentStatus Status)
{
    /// <summary>PaymentProcessing's status query attempts; nightly reconciliation must wait until all 3 have run.</summary>
    public int RetryCount { get; init; }
}
