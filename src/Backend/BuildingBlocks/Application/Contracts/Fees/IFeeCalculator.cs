namespace PayLink.BuildingBlocks.Application.Contracts.Fees;

/// <summary>
/// Public contract for calculating a fee quote. FeesCommissions owns fee rules and promotions.
/// </summary>
public interface IFeeCalculator
{
    Task<FeeQuote> CalculateAsync(FeeCalculationRequest request, CancellationToken cancellationToken = default);
}

public sealed record FeeCalculationRequest(string BillerCode, decimal BillAmount, DateTimeOffset OccurredAtUtc);

public sealed record FeeQuote(decimal ServiceFee, decimal PromoApplied, decimal AgentCommission);
