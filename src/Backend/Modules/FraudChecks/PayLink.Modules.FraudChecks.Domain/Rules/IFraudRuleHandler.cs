using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

/// <summary>
/// Chain of Responsibility handler contract for pre-payment fraud and limit validation.
/// </summary>
public interface IFraudRuleHandler
{
    IFraudRuleHandler SetNext(IFraudRuleHandler next);

    FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config);
}
