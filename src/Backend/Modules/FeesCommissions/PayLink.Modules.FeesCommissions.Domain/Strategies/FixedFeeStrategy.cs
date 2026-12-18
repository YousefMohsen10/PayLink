using PayLink.Modules.FeesCommissions.Domain.ValueObjects;

namespace PayLink.Modules.FeesCommissions.Domain.Strategies;

public sealed class FixedFeeStrategy : IFeeStrategy
{
    public decimal FixedAmount { get; }

    public FixedFeeStrategy(decimal fixedAmount)
    {
        FixedAmount = MoneyRounding.EnsureNonNegativeFee(fixedAmount, message: "Fixed fee amount cannot be negative.");
    }

    public decimal Calculate(decimal billAmount)
    {
        MoneyRounding.EnsurePositiveBillAmount(billAmount);
        return FixedAmount;
    }
}
