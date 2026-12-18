using PayLink.Modules.FeesCommissions.Domain.Enums;

namespace PayLink.Modules.FeesCommissions.Application.DTOs;

public sealed record FeeTierInputDto(decimal MinimumAmount, decimal? MaximumAmount, decimal FeeAmount);

public sealed record FeeRuleInputDto(
    string BillerCode,
    string Name,
    FeeType FeeType,
    decimal? FixedAmount = null,
    decimal? PercentageRate = null,
    decimal? MinimumFee = null,
    decimal? MaximumFee = null,
    IReadOnlyList<FeeTierInputDto>? Tiers = null,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveToUtc = null);

public sealed record PromotionInputDto(
    string BillerCode,
    string PromotionCode,
    string Name,
    decimal FeeOverrideAmount,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    bool IsActive = true);

public sealed record UpdateFeeConfigRequest(
    IReadOnlyList<FeeRuleInputDto>? Rules = null,
    PromotionInputDto? Promotion = null,
    decimal? AgentCommissionRate = null,
    string? Reason = null);

public sealed record FeeRuleSnapshotDto(
    Guid FeeRuleId,
    string BillerCode,
    string Name,
    string FeeType,
    decimal? FixedAmount,
    decimal? PercentageRate,
    decimal? MinimumFee,
    decimal? MaximumFee,
    bool IsActive,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc);

public sealed record PromotionSnapshotDto(
    Guid PromotionId,
    string BillerCode,
    string PromotionCode,
    string Name,
    decimal FeeOverrideAmount,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    bool IsActive);

public sealed record FeeConfigurationSnapshotDto(
    decimal AgentCommissionRate,
    IReadOnlyList<FeeRuleSnapshotDto> ActiveRules,
    IReadOnlyList<PromotionSnapshotDto> Promotions);
