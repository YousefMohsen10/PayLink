using Microsoft.EntityFrameworkCore;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Repositories;

public sealed class EfFeeRuleRepository(
    FeesCommissionsDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IFeeRuleRepository
{
    public async Task<FeeRule?> GetActiveRuleAsync(
        string billerCode,
        DateTimeOffset atUtc,
        CancellationToken cancellationToken = default)
    {
        var normalized = billerCode.Trim().ToUpperInvariant();
        var candidates = await dbContext.FeeRules
            .AsNoTracking()
            .Include(rule => rule.Tiers)
            .Where(rule => rule.BillerCode == normalized && rule.IsActive)
            .OrderByDescending(rule => rule.EffectiveFromUtc)
            .ToListAsync(cancellationToken);

        return candidates.FirstOrDefault(rule => rule.IsEffectiveAt(atUtc));
    }

    public async Task<IReadOnlyList<FeeRule>> GetAllRulesAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.FeeRules
            .Include(rule => rule.Tiers)
            .OrderBy(rule => rule.BillerCode)
            .ThenByDescending(rule => rule.EffectiveFromUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveRuleAsync(FeeRule rule, CancellationToken cancellationToken = default)
    {
        var exists = await dbContext.FeeRules.AnyAsync(r => r.FeeRuleId == rule.FeeRuleId, cancellationToken);
        if (!exists)
        {
            await dbContext.FeeRules.AddAsync(rule, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Promotion?> GetActivePromotionForBillerAsync(
        string billerCode,
        DateTimeOffset atUtc,
        CancellationToken cancellationToken = default)
    {
        var normalized = billerCode.Trim().ToUpperInvariant();
        var candidates = await dbContext.Promotions
            .AsNoTracking()
            .Where(promo => promo.BillerCode == normalized && promo.IsActive)
            .OrderByDescending(promo => promo.StartsAtUtc)
            .ToListAsync(cancellationToken);

        return candidates.FirstOrDefault(promo => promo.IsActiveAt(atUtc));
    }

    public async Task<IReadOnlyList<Promotion>> GetAllPromotionsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Promotions
            .AsNoTracking()
            .OrderByDescending(promo => promo.StartsAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task SavePromotionAsync(Promotion promotion, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.Promotions
            .FirstOrDefaultAsync(p => p.PromotionCode == promotion.PromotionCode, cancellationToken);

        if (existing is not null)
        {
            dbContext.Promotions.Remove(existing);
        }

        await dbContext.Promotions.AddAsync(promotion, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<decimal> GetAgentCommissionRateAsync(CancellationToken cancellationToken = default)
    {
        var setting = await dbContext.FeeSystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SettingKey == FeeSystemSetting.DefaultKey, cancellationToken);

        return setting?.AgentCommissionRate ?? Commission.DefaultAgentCommissionRate;
    }

    public async Task SaveAgentCommissionRateAsync(decimal commissionRate, CancellationToken cancellationToken = default)
    {
        var setting = await dbContext.FeeSystemSettings
            .FirstOrDefaultAsync(s => s.SettingKey == FeeSystemSetting.DefaultKey, cancellationToken);

        if (setting is null)
        {
            await dbContext.FeeSystemSettings.AddAsync(
                new FeeSystemSetting(commissionRate, dateTimeProvider.UtcNow),
                cancellationToken);
        }
        else
        {
            setting.UpdateCommissionRate(commissionRate, dateTimeProvider.UtcNow);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
