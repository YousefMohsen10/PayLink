namespace PayLink.Modules.Reconciliation.Domain.Entities;

public enum ReconciliationDiscrepancyType
{
    BillerSettledPayLinkFailed,
    PayLinkCompletedMissingInBiller,
    AmountMismatch,
    UnknownPaymentMissingInBiller,
    DuplicateSettlement,
    UnmatchedSettlement,
    StatusMismatch,
    UnknownPaymentAwaitingRetries
}

public enum ReconciliationSeverity { Low, Medium, High }

public sealed record ReconciliationDiscrepancy(
    string PaymentReference,
    ReconciliationDiscrepancyType Type,
    ReconciliationSeverity Severity,
    decimal? PayLinkAmount,
    decimal? SettlementAmount,
    string Description);
