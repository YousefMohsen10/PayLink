using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.ValueObjects;

namespace PayLink.Modules.FeesCommissions.Domain.Strategies;

/// <summary>
/// Wraps a standard fee strategy with an active single-biller promotion override.
/// </summary>
public sealed class PromotionFeeStrategy : IFeeStrategy
{
    private readonly IFeeStrategy _innerStrategy;
    private readonly Promotion _promotion;
    private readonly DateTimeOffset _evaluatedAtUtc;

    public PromotionFeeStrategy(IFeeStrategy innerStrategy, Promotion promotion, DateTimeOffset evaluatedAtUtc)
    {
        _innerStrategy = innerStrategy ?? throw new ArgumentNullException(nameof(innerStrategy));
        _promotion = promotion ?? throw new ArgumentNullException(nameof(promotion));
        _evaluatedAtUtc = evaluatedAtUtc;
    }

    public decimal Calculate(decimal billAmount)
    {
        var standardFee = _innerStrategy.Calculate(billAmount);
        if (!_promotion.IsActiveAt(_evaluatedAtUtc))
        {
            return standardFee;
        }

        return MoneyRounding.RoundEgp(_promotion.ApplyOverride(standardFee));
    }

    public (decimal EffectiveFee, decimal PromoDiscount) CalculateWithDiscount(decimal billAmount)
    {
        var standardFee = _innerStrategy.Calculate(billAmount);
        if (!_promotion.IsActiveAt(_evaluatedAtUtc))
        {
            return (standardFee, 0.00m);
        }

        var effectiveFee = MoneyRounding.RoundEgp(_promotion.ApplyOverride(standardFee));
        var discount = MoneyRounding.RoundEgp(Math.Max(0m, standardFee - effectiveFee));
        return (effectiveFee, discount);
    }
}
