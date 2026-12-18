using PayLink.Modules.FraudChecks.Domain.Enums;

namespace PayLink.Modules.FraudChecks.Application.DTOs;

public sealed record UpdateFraudLimitsRequest(
    decimal BasicDailyLimit,
    decimal VerifiedDailyLimit,
    decimal MinSinglePayment,
    decimal MaxSinglePayment,
    int VelocityMaxAttempts,
    int VelocityWindowSeconds,
    int VelocityBlockMinutes,
    string? Reason = null);

public sealed record FraudConfigurationDto(
    Guid FraudConfigId,
    decimal BasicDailyLimit,
    decimal VerifiedDailyLimit,
    decimal MinSinglePayment,
    decimal MaxSinglePayment,
    int VelocityMaxAttempts,
    int VelocityWindowSeconds,
    int VelocityBlockMinutes,
    Guid? UpdatedByAccountId,
    DateTimeOffset UpdatedAtUtc);

public sealed record AccountBlockRequest(
    bool IsBlocked,
    string Reason);

public sealed record AccountBlockStatusDto(
    Guid AccountId,
    AccountVerificationTier VerificationTier,
    bool IsManuallyBlocked,
    string? ManualBlockReason,
    DateTimeOffset? VelocityBlockedUntilUtc,
    string? VelocityBlockReason,
    DateTimeOffset UpdatedAtUtc);
