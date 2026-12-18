using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Application.Abstractions;

public interface IFeeRuleRepository
{
    Task<FeeRule?> GetActiveRuleAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeeRule>> GetAllRulesAsync(CancellationToken cancellationToken = default);
    Task SaveRuleAsync(FeeRule rule, CancellationToken cancellationToken = default);

    Task<Promotion?> GetActivePromotionForBillerAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Promotion>> GetAllPromotionsAsync(CancellationToken cancellationToken = default);
    Task SavePromotionAsync(Promotion promotion, CancellationToken cancellationToken = default);

    Task<decimal> GetAgentCommissionRateAsync(CancellationToken cancellationToken = default);
    Task SaveAgentCommissionRateAsync(decimal commissionRate, CancellationToken cancellationToken = default);
}
