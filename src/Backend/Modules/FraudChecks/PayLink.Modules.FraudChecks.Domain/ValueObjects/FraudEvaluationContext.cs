using PayLink.Modules.FraudChecks.Domain.Enums;

namespace PayLink.Modules.FraudChecks.Domain.ValueObjects;

public sealed record FraudEvaluationContext(
    Guid AccountId,
    decimal BillAmount,
    AccountVerificationTier VerificationTier,
    bool IsManuallyBlocked,
    string? ManualBlockReason,
    DateTimeOffset? VelocityBlockedUntilUtc,
    decimal DailyBillAmountTotal,
    int PriorAttemptsInWindow,
    DateTimeOffset EvaluatedAtUtc);

public sealed record FraudEvaluationOutcome(
    bool IsApproved,
    string? ReasonCode = null,
    string? Message = null,
    bool TriggerVelocityBlock = false)
{
    public static FraudEvaluationOutcome Approved() => new(true);

    public static FraudEvaluationOutcome Rejected(string reasonCode, string message, bool triggerVelocityBlock = false) =>
        new(false, reasonCode, message, triggerVelocityBlock);
}
