using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.Modules.FeesCommissions.Application.Abstractions;

namespace PayLink.Modules.FeesCommissions.Application.Services;

public sealed class FeeCalculatorService(IFeeRuleRepository repository) : IFeeCalculator
{
    public Task<FeeQuote> CalculateAsync(FeeCalculationRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
