using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using PayLink.Modules.FeesCommissions.Domain.Strategies;
using PayLink.Modules.FeesCommissions.Domain.ValueObjects;

namespace PayLink.Modules.FeesCommissions.Application.Services;

public sealed class FeeCalculatorService(IFeeRuleRepository repository) : IFeeCalculator
{
    public async Task<FeeQuote> CalculateAsync(FeeCalculationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        MoneyRounding.EnsurePositiveBillAmount(request.BillAmount);

        var billerCode = request.BillerCode?.Trim().ToUpperInvariant()
            ?? throw new FeesDomainException("INVALID_BILLER_CODE", "Biller code is required.");

        var rule = await repository.GetActiveRuleAsync(billerCode, request.OccurredAtUtc, cancellationToken)
            ?? throw new FeesDomainException("FEE_RULE_NOT_FOUND", $"No active fee rule configured for biller '{billerCode}'.");

        var activePromo = await repository.GetActivePromotionForBillerAsync(billerCode, request.OccurredAtUtc, cancellationToken);
        var strategy = FeeStrategyResolver.ResolveWithOptionalPromotion(rule, activePromo, request.OccurredAtUtc);

        decimal effectiveFee;
        decimal promoApplied;
        if (strategy is PromotionFeeStrategy promoStrategy)
        {
            (effectiveFee, promoApplied) = promoStrategy.CalculateWithDiscount(request.BillAmount);
        }
        else
        {
            effectiveFee = strategy.Calculate(request.BillAmount);
            promoApplied = 0.00m;
        }

        var commissionRate = await repository.GetAgentCommissionRateAsync(cancellationToken);
        var agentCommission = Commission.CalculateAmount(effectiveFee, commissionRate);

        return new FeeQuote(effectiveFee, promoApplied, agentCommission);
    }
}
