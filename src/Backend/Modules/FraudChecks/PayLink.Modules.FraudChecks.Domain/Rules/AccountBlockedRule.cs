using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

public sealed class AccountBlockedRule : FraudRuleHandlerBase
{
    public override FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
    {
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

        return PassToNext(context, config);
    }
}
