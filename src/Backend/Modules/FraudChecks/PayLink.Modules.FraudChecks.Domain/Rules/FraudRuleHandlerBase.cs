using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

public abstract class FraudRuleHandlerBase : IFraudRuleHandler
{
    private IFraudRuleHandler? _next;

    public IFraudRuleHandler SetNext(IFraudRuleHandler next)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        return next;
    }

    public abstract FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config);

    protected FraudEvaluationOutcome PassToNext(FraudEvaluationContext context, FraudConfiguration config) =>
        _next is null
            ? FraudEvaluationOutcome.Approved()
            : _next.Evaluate(context, config);
}
