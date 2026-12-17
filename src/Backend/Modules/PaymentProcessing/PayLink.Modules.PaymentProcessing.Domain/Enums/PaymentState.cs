namespace PayLink.Modules.PaymentProcessing.Domain.Enums;

/// <summary>
/// Exact 8-state payment lifecycle defined in PayLink Section 2.5.
/// </summary>
public enum PaymentState
{
    Initiated,
    FundsHeld,
    Rejected,
    SentToBiller,
    Completed,
    Failed,
    Unknown,
    Refunded
}
