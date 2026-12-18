using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;

namespace PayLink.Modules.FraudChecks.Domain.Rules;

/// <summary>
/// Composes the ordered PayLink fraud validation pipeline:
/// AccountBlocked -> SinglePaymentBounds -> DailyLimit -> VelocityCheck.
/// </summary>
public sealed class FraudRuleChain
{
    private readonly IFraudRuleHandler _head;

    public FraudRuleChain(IEnumerable<IFraudRuleHandler> handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);
        var list = handlers.ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("Fraud rule chain requires at least one handler.", nameof(handlers));
        }

        for (var i = 0; i < list.Count - 1; i++)
        {
            list[i].SetNext(list[i + 1]);
        }

        _head = list[0];
    }

    public static FraudRuleChain CreateDefault() =>
        new(
        [
            new AccountBlockedRule(),
            new SinglePaymentBoundsRule(),
            new DailyLimitRule(),
            new VelocityCheckRule()
        ]);

    public FraudEvaluationOutcome Evaluate(FraudEvaluationContext context, FraudConfiguration config)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(config);
        return _head.Evaluate(context, config);
    }
}
