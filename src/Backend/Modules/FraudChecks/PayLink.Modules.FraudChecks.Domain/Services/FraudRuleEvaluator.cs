using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Services;

/// <summary>
/// Initial monolithic fraud rule evaluator prior to Chain of Responsibility refactoring.
/// </summary>
public sealed class FraudRuleEvaluator
{
    public FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(config);

        if (context.IsManuallyBlocked)
        {
            return FraudEvaluationOutcome.Rejected(
                "ACCOUNT_BLOCKED",
                $"Account is blocked: {context.ManualBlockReason ?? "Manual support block."}");
        }

        if (context.VelocityBlockedUntilUtc.HasValue && context.EvaluatedAtUtc < context.VelocityBlockedUntilUtc.Value)
        {
            return FraudEvaluationOutcome.Rejected(
                "ACCOUNT_BLOCKED",
                $"Account is temporarily blocked due to velocity limits until {context.VelocityBlockedUntilUtc.Value:O}.");
        }

        if (context.BillAmount < config.MinSinglePayment)
        {
            return FraudEvaluationOutcome.Rejected(
                "BELOW_MIN_SINGLE_PAYMENT",
                $"Bill amount {context.BillAmount:F2} EGP is below the minimum single payment of {config.MinSinglePayment:F2} EGP.");
        }

        if (context.BillAmount > config.MaxSinglePayment)
        {
            return FraudEvaluationOutcome.Rejected(
                "EXCEEDS_MAX_SINGLE_PAYMENT",
                $"Bill amount {context.BillAmount:F2} EGP exceeds the maximum single payment of {config.MaxSinglePayment:F2} EGP.");
        }

        var dailyLimit = config.GetDailyLimit(context.VerificationTier);
        var projectedTotal = decimal.Round(context.DailyBillAmountTotal + context.BillAmount, 2, MidpointRounding.AwayFromZero);
        if (projectedTotal > dailyLimit)
        {
            var remaining = decimal.Round(Math.Max(0m, dailyLimit - context.DailyBillAmountTotal), 2, MidpointRounding.AwayFromZero);
            return FraudEvaluationOutcome.Rejected(
                "DAILY_LIMIT_EXCEEDED",
                $"Daily bill-amount limit of {dailyLimit:F2} EGP exceeded. Remaining daily allowance: {remaining:F2} EGP.");
        }

        if (context.PriorAttemptsInWindow >= config.VelocityMaxAttempts)
        {
            return FraudEvaluationOutcome.Rejected(
                "VELOCITY_LIMIT_EXCEEDED",
                $"Exceeded {config.VelocityMaxAttempts} payment attempts within {config.VelocityWindowSeconds} seconds. Account blocked for {config.VelocityBlockMinutes} minutes.",
                triggerVelocityBlock: true);
        }

        return FraudEvaluationOutcome.Approved();
    }
}
