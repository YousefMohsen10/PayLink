using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Application.DTOs;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;

namespace PayLink.Modules.FeesCommissions.Application.Services;

/// <summary>
/// Applies runtime fee, promotion, and commission rate updates without redeployment (FR-24).
/// </summary>
public sealed class FeeAdminConfigurationService(
    IFeeRuleRepository repository,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public async Task<FeeConfigurationSnapshotDto> GetCurrentConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var rules = await repository.GetAllRulesAsync(cancellationToken);
        var promotions = await repository.GetAllPromotionsAsync(cancellationToken);
        var rate = await repository.GetAgentCommissionRateAsync(cancellationToken);

        return MapSnapshot(rate, rules, promotions);
    }

    public async Task<FeeConfigurationSnapshotDto> UpdateConfigurationAsync(
        UpdateFeeConfigRequest request,
        Guid actorId,
        string actorRole,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var nowUtc = dateTimeProvider.UtcNow;
        var beforeSnapshot = await GetCurrentConfigurationAsync(cancellationToken);

        if (request.AgentCommissionRate.HasValue)
        {
            var rate = request.AgentCommissionRate.Value;
            if (rate < 0m || rate > 1m)
            {
                throw new FeesDomainException("INVALID_COMMISSION_RATE", "Agent commission rate must be between 0 and 1.");
            }

            await repository.SaveAgentCommissionRateAsync(rate, cancellationToken);
        }

        if (request.Rules is not null)
        {
            var existingRules = await repository.GetAllRulesAsync(cancellationToken);

            foreach (var ruleInput in request.Rules)
            {
                var effectiveFrom = ruleInput.EffectiveFromUtc ?? nowUtc;
                var newRule = BuildRule(ruleInput, effectiveFrom);

                foreach (var active in existingRules.Where(r =>
                             r.IsActive &&
                             string.Equals(r.BillerCode, newRule.BillerCode, StringComparison.OrdinalIgnoreCase)))
                {
                    active.Deactivate(nowUtc);
                    await repository.SaveRuleAsync(active, cancellationToken);
                }

                await repository.SaveRuleAsync(newRule, cancellationToken);
            }
        }

        if (request.Promotion is not null)
        {
            var promoInput = request.Promotion;
            var candidate = new Promotion(
                promoInput.BillerCode,
                promoInput.PromotionCode,
                promoInput.Name,
                promoInput.FeeOverrideAmount,
                promoInput.StartsAtUtc,
                promoInput.EndsAtUtc,
                promoInput.IsActive);

            if (candidate.IsActive)
            {
                var existingPromotions = await repository.GetAllPromotionsAsync(cancellationToken);
                var conflict = existingPromotions.FirstOrDefault(existing =>
                    existing.IsActive &&
                    !string.Equals(existing.PromotionCode, candidate.PromotionCode, StringComparison.OrdinalIgnoreCase) &&
                    existing.OverlapsWith(candidate));

                if (conflict is not null)
                {
                    throw new FeesDomainException(
                        "OVERLAPPING_PROMOTION",
                        $"Promotion '{candidate.PromotionCode}' for '{candidate.BillerCode}' overlaps active promotion '{conflict.PromotionCode}' on '{conflict.BillerCode}'. Only one biller may have an active promotion at a time.");
                }
            }

            await repository.SavePromotionAsync(candidate, cancellationToken);
        }

        var afterSnapshot = await GetCurrentConfigurationAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    actorId == Guid.Empty ? null : actorId,
                    string.IsNullOrWhiteSpace(actorRole) ? "Admin" : actorRole,
                    "UpdateFeeConfiguration",
                    "FeeConfiguration",
                    "GLOBAL",
                    JsonSerializer.Serialize(beforeSnapshot),
                    JsonSerializer.Serialize(new { request.Reason, Configuration = afterSnapshot }),
                    nowUtc),
                cancellationToken);
        }

        return afterSnapshot;
    }

    private static FeeRule BuildRule(FeeRuleInputDto input, DateTimeOffset effectiveFromUtc) =>
        input.FeeType switch
        {
            FeeType.Fixed => FeeRule.CreateFixed(
                input.BillerCode,
                input.Name,
                input.FixedAmount ?? throw new FeesDomainException("INVALID_FEE_AMOUNT", "Fixed fee amount is required."),
                effectiveFromUtc,
                effectiveToUtc: input.EffectiveToUtc),

            FeeType.Percentage => FeeRule.CreatePercentage(
                input.BillerCode,
                input.Name,
                input.PercentageRate ?? throw new FeesDomainException("INVALID_FEE_RATE", "Percentage rate is required."),
                input.MinimumFee,
                input.MaximumFee,
                effectiveFromUtc,
                effectiveToUtc: input.EffectiveToUtc),

            FeeType.Tiered => FeeRule.CreateTiered(
                input.BillerCode,
                input.Name,
                (input.Tiers ?? []).Select(t => (t.MinimumAmount, t.MaximumAmount, t.FeeAmount)),
                effectiveFromUtc,
                effectiveToUtc: input.EffectiveToUtc),

            _ => throw new FeesDomainException("UNSUPPORTED_FEE_TYPE", $"Unsupported fee type '{input.FeeType}'.")
        };

    private static FeeConfigurationSnapshotDto MapSnapshot(
        decimal rate,
        IReadOnlyList<FeeRule> rules,
        IReadOnlyList<Promotion> promotions) =>
        new(
            rate,
            rules.Where(r => r.IsActive)
                .Select(r => new FeeRuleSnapshotDto(
                    r.FeeRuleId,
                    r.BillerCode,
                    r.Name,
                    r.FeeType.ToString(),
                    r.FixedAmount,
                    r.PercentageRate,
                    r.MinimumFee,
                    r.MaximumFee,
                    r.IsActive,
                    r.EffectiveFromUtc,
                    r.EffectiveToUtc))
                .ToList(),
            promotions
                .Select(p => new PromotionSnapshotDto(
                    p.PromotionId,
                    p.BillerCode,
                    p.PromotionCode,
                    p.Name,
                    p.FeeOverrideAmount,
                    p.StartsAtUtc,
                    p.EndsAtUtc,
                    p.IsActive))
                .ToList());
}
