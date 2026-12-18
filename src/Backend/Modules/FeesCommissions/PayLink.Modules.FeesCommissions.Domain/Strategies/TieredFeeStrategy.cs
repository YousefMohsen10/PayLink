using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using PayLink.Modules.FeesCommissions.Domain.ValueObjects;

namespace PayLink.Modules.FeesCommissions.Domain.Strategies;

public sealed class TieredFeeStrategy : IFeeStrategy
{
    private readonly IReadOnlyList<FeeTier> _tiers;

    public TieredFeeStrategy(IEnumerable<FeeTier> tiers)
    {
        ArgumentNullException.ThrowIfNull(tiers);

        var ordered = tiers.OrderBy(t => t.MinimumAmount).ToList();
        if (ordered.Count == 0)
        {
            throw new FeesDomainException("EMPTY_FEE_TIERS", "Tiered fee strategy requires at least one tier.");
        }

        _tiers = ordered;
    }

    public decimal Calculate(decimal billAmount)
    {
        MoneyRounding.EnsurePositiveBillAmount(billAmount);

        var matched = _tiers.FirstOrDefault(t => t.Matches(billAmount))
            ?? throw new FeesDomainException("NO_MATCHING_FEE_TIER", $"No fee tier matched bill amount {billAmount:F2} EGP.");

        var rawFee = matched.PercentageRate.HasValue
            ? billAmount * matched.PercentageRate.Value
            : matched.FeeAmount;

        return MoneyRounding.RoundEgp(rawFee);
    }
}
