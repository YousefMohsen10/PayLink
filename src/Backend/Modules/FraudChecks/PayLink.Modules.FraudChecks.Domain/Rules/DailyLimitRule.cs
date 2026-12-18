using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

public sealed class DailyLimitRule : FraudRuleHandlerBase
{
    public override FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
    {
        var dailyLimit = config.GetDailyLimit(context.VerificationTier);
        var projectedTotal = decimal.Round(context.DailyBillAmountTotal + context.BillAmount, 2, MidpointRounding.AwayFromZero);

        if (projectedTotal > dailyLimit)
        {
            var remaining = decimal.Round(Math.Max(0m, dailyLimit - context.DailyBillAmountTotal), 2, MidpointRounding.AwayFromZero);
            return FraudEvaluationOutcome.Rejected(
                "DAILY_LIMIT_EXCEEDED",
                $"Daily bill-amount limit of {dailyLimit:F2} EGP exceeded. Remaining daily allowance: {remaining:F2} EGP.");
        }

        return PassToNext(context, config);
    }
}
