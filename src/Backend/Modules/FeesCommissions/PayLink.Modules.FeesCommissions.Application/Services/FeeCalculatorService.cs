using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;

namespace PayLink.Modules.FeesCommissions.Application.Services;

public sealed class FeeCalculatorService(IFeeRuleRepository repository) : IFeeCalculator
{
    public async Task<FeeQuote> CalculateAsync(FeeCalculationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.BillAmount <= 0m)
        {
            throw new FeesDomainException("INVALID_BILL_AMOUNT", "Bill amount must be greater than zero.");
        }

        var billerCode = request.BillerCode?.Trim().ToUpperInvariant()
            ?? throw new FeesDomainException("INVALID_BILLER_CODE", "Biller code is required.");

        var rule = await repository.GetActiveRuleAsync(billerCode, request.OccurredAtUtc, cancellationToken)
            ?? throw new FeesDomainException("FEE_RULE_NOT_FOUND", $"No active fee rule configured for biller '{billerCode}'.");

        var standardFee = rule.CalculateStandardFee(request.BillAmount);
        var activePromo = await repository.GetActivePromotionForBillerAsync(billerCode, request.OccurredAtUtc, cancellationToken);

        decimal effectiveFee;
        decimal promoApplied;
        if (activePromo is not null && activePromo.IsActiveAt(request.OccurredAtUtc))
        {
            effectiveFee = activePromo.ApplyOverride(standardFee);
            promoApplied = decimal.Round(Math.Max(0m, standardFee - effectiveFee), 2, MidpointRounding.AwayFromZero);
        }
        else
        {
            effectiveFee = standardFee;
            promoApplied = 0.00m;
        }

        var commissionRate = await repository.GetAgentCommissionRateAsync(cancellationToken);
        var agentCommission = Commission.CalculateAmount(effectiveFee, commissionRate);

        return new FeeQuote(effectiveFee, promoApplied, agentCommission);
    }
}
