using PayLink.Modules.FeesCommissions.Domain.Exceptions;

namespace PayLink.Modules.FeesCommissions.Domain.ValueObjects;

/// <summary>
/// Centralizes exact EGP decimal rounding and monetary invariant guards.
/// </summary>
public static class MoneyRounding
{
    public static decimal RoundEgp(decimal amount) =>
        decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static decimal EnsurePositiveBillAmount(decimal billAmount)
    {
        if (billAmount <= 0m)
        {
            throw new FeesDomainException("INVALID_BILL_AMOUNT", "Bill amount must be greater than zero.");
        }

        return billAmount;
    }

    public static decimal EnsureNonNegativeFee(decimal amount, string errorCode = "INVALID_FEE_AMOUNT", string? message = null)
    {
        if (amount < 0m)
        {
            throw new FeesDomainException(errorCode, message ?? "Fee amount cannot be negative.");
        }

        return RoundEgp(amount);
    }
}
