using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

public sealed class VelocityCheckRule : FraudRuleHandlerBase
{
    public override FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
    {
        if (context.PriorAttemptsInWindow >= config.VelocityMaxAttempts)
        {
            return FraudEvaluationOutcome.Rejected(
                "VELOCITY_LIMIT_EXCEEDED",
                $"Exceeded {config.VelocityMaxAttempts} payment attempts within {config.VelocityWindowSeconds} seconds. Account blocked for {config.VelocityBlockMinutes} minutes.",
                triggerVelocityBlock: true);
        }

        return PassToNext(context, config);
    }
}
