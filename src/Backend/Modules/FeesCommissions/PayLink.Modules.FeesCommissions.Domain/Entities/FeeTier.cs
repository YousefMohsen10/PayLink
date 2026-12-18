using PayLink.Modules.FeesCommissions.Domain.Exceptions;

namespace PayLink.Modules.FeesCommissions.Domain.Entities;

public sealed class FeeTier
{
    public Guid FeeTierId { get; private set; }
    public Guid FeeRuleId { get; private set; }
    public decimal MinimumAmount { get; private set; }
    public decimal? MaximumAmount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public decimal? PercentageRate { get; private set; }

    private FeeTier()
    {
    }

    public FeeTier(
        Guid feeRuleId,
        decimal minimumAmount,
        decimal? maximumAmount,
        decimal feeAmount,
        decimal? percentageRate = null)
    {
        if (minimumAmount < 0m)
        {
            throw new FeesDomainException("INVALID_TIER_BOUNDS", "Tier minimum amount cannot be negative.");
        }

        if (maximumAmount.HasValue && maximumAmount.Value < minimumAmount)
        {
            throw new FeesDomainException("INVALID_TIER_BOUNDS", "Tier maximum amount must be greater than or equal to minimum amount.");
        }

        if (feeAmount < 0m)
        {
            throw new FeesDomainException("INVALID_FEE_AMOUNT", "Tier fee amount cannot be negative.");
        }

        if (percentageRate.HasValue && (percentageRate.Value < 0m || percentageRate.Value > 1m))
        {
            throw new FeesDomainException("INVALID_FEE_RATE", "Tier percentage rate must be between 0 and 1.");
        }

        FeeTierId = Guid.NewGuid();
        FeeRuleId = feeRuleId;
        MinimumAmount = decimal.Round(minimumAmount, 2, MidpointRounding.AwayFromZero);
        MaximumAmount = maximumAmount.HasValue
            ? decimal.Round(maximumAmount.Value, 2, MidpointRounding.AwayFromZero)
            : null;
        FeeAmount = decimal.Round(feeAmount, 2, MidpointRounding.AwayFromZero);
        PercentageRate = percentageRate;
    }

    public bool Matches(decimal billAmount) =>
        billAmount >= MinimumAmount && (!MaximumAmount.HasValue || billAmount <= MaximumAmount.Value);
}
