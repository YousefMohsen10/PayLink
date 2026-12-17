using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using PayLink.Modules.FeesCommissions.Domain.ValueObjects;

namespace PayLink.Modules.FeesCommissions.Domain.Strategies;

public sealed class PercentageFeeStrategy : IFeeStrategy
{
    public decimal PercentageRate { get; }
    public decimal? MinimumFee { get; }
    public decimal? MaximumFee { get; }

    public PercentageFeeStrategy(decimal percentageRate, decimal? minimumFee = null, decimal? maximumFee = null)
    {
        if (percentageRate < 0m || percentageRate > 1m)
        {
            throw new FeesDomainException("INVALID_FEE_RATE", "Percentage rate must be between 0 and 1.");
        }

        var normalizedMin = minimumFee.HasValue
            ? MoneyRounding.EnsureNonNegativeFee(minimumFee.Value, message: "Minimum fee cannot be negative.")
            : (decimal?)null;

        var normalizedMax = maximumFee.HasValue
            ? MoneyRounding.EnsureNonNegativeFee(maximumFee.Value, message: "Maximum fee cannot be negative.")
            : (decimal?)null;

        if (normalizedMin.HasValue && normalizedMax.HasValue && normalizedMin.Value > normalizedMax.Value)
        {
            throw new FeesDomainException("INVALID_FEE_BOUNDS", "Minimum fee cannot exceed maximum fee.");
        }

        PercentageRate = percentageRate;
        MinimumFee = normalizedMin;
        MaximumFee = normalizedMax;
    }

    public decimal Calculate(decimal billAmount)
    {
        MoneyRounding.EnsurePositiveBillAmount(billAmount);

        var calculated = MoneyRounding.RoundEgp(billAmount * PercentageRate);

        if (MinimumFee.HasValue && calculated < MinimumFee.Value)
        {
            calculated = MinimumFee.Value;
        }

        if (MaximumFee.HasValue && calculated > MaximumFee.Value)
        {
            calculated = MaximumFee.Value;
        }

        return MoneyRounding.RoundEgp(calculated);
    }
}
