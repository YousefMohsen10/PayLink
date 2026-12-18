using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

public sealed class SinglePaymentBoundsRule : FraudRuleHandlerBase
{
    public override FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
    {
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

        return PassToNext(context, config);
    }
}
