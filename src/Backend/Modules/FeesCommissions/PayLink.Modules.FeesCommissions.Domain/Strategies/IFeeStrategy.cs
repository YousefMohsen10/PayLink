namespace PayLink.Modules.FeesCommissions.Domain.Strategies;

/// <summary>
/// Strategy contract for computing a PayLink utility service fee using exact decimal arithmetic.
/// </summary>
public interface IFeeStrategy
{
    decimal Calculate(decimal billAmount);
}
