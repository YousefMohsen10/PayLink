using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Rules;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Services;

public sealed class FraudRuleEvaluator(FraudRuleChain? chain = null)
{
    private readonly FraudRuleChain _chain = chain ?? FraudRuleChain.CreateDefault();

    public FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config) =>
        _chain.Evaluate(context, config);
}
