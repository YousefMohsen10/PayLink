using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;

namespace PayLink.Modules.FeesCommissions.Domain.Strategies;

/// <summary>
/// Resolves a configured <see cref="FeeRule"/> into its concrete <see cref="IFeeStrategy"/>.
/// </summary>
public static class FeeStrategyResolver
{
    public static IFeeStrategy Resolve(FeeRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        return rule.FeeType switch
        {
            FeeType.Fixed => new FixedFeeStrategy(rule.FixedAmount ?? 0m),
            FeeType.Percentage => new PercentageFeeStrategy(rule.PercentageRate ?? 0m, rule.MinimumFee, rule.MaximumFee),
            FeeType.Tiered => new TieredFeeStrategy(rule.Tiers),
            _ => throw new FeesDomainException("UNSUPPORTED_FEE_TYPE", $"Unsupported fee type '{rule.FeeType}'.")
        };
    }

    public static IFeeStrategy ResolveWithOptionalPromotion(
        FeeRule rule,
        Promotion? promotion,
        DateTimeOffset evaluatedAtUtc)
    {
        var baseStrategy = Resolve(rule);
        if (promotion is not null && promotion.IsActiveAt(evaluatedAtUtc))
        {
            return new PromotionFeeStrategy(baseStrategy, promotion, evaluatedAtUtc);
        }

        return baseStrategy;
    }
}
