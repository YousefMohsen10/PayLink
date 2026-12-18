using PayLink.Modules.FraudChecks.Domain.Enums;
using PayLink.Modules.FraudChecks.Domain.Exceptions;

namespace PayLink.Modules.FraudChecks.Domain.Entities;

public sealed class FraudConfiguration
{
    public const decimal DefaultBasicDailyLimit = 5_000.00m;
    public const decimal DefaultVerifiedDailyLimit = 30_000.00m;
    public const decimal DefaultMinSinglePayment = 5.00m;
    public const decimal DefaultMaxSinglePayment = 10_000.00m;
    public const int DefaultVelocityMaxAttempts = 5;
    public const int DefaultVelocityWindowSeconds = 60;
    public const int DefaultVelocityBlockMinutes = 10;

    public Guid FraudConfigId { get; private set; }
    public decimal BasicDailyLimit { get; private set; }
    public decimal VerifiedDailyLimit { get; private set; }
    public decimal MinSinglePayment { get; private set; }
    public decimal MaxSinglePayment { get; private set; }
    public int VelocityMaxAttempts { get; private set; }
    public int VelocityWindowSeconds { get; private set; }
    public int VelocityBlockMinutes { get; private set; }
    public Guid? UpdatedByAccountId { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private FraudConfiguration()
    {
    }

    public static FraudConfiguration CreateDefault(DateTimeOffset updatedAtUtc) =>
        new()
        {
            FraudConfigId = Guid.NewGuid(),
            BasicDailyLimit = DefaultBasicDailyLimit,
            VerifiedDailyLimit = DefaultVerifiedDailyLimit,
            MinSinglePayment = DefaultMinSinglePayment,
            MaxSinglePayment = DefaultMaxSinglePayment,
            VelocityMaxAttempts = DefaultVelocityMaxAttempts,
            VelocityWindowSeconds = DefaultVelocityWindowSeconds,
            VelocityBlockMinutes = DefaultVelocityBlockMinutes,
            UpdatedAtUtc = updatedAtUtc
        };

    public void Update(
        decimal basicDailyLimit,
        decimal verifiedDailyLimit,
        decimal minSinglePayment,
        decimal maxSinglePayment,
        int velocityMaxAttempts,
        int velocityWindowSeconds,
        int velocityBlockMinutes,
        Guid? updatedByAccountId,
        DateTimeOffset updatedAtUtc)
    {
        if (minSinglePayment <= 0m)
        {
            throw new FraudDomainException("INVALID_SINGLE_LIMIT", "Minimum single payment must be greater than zero.");
        }

        if (maxSinglePayment < minSinglePayment)
        {
            throw new FraudDomainException("INVALID_SINGLE_LIMIT", "Maximum single payment must be greater than or equal to minimum single payment.");
        }

        if (basicDailyLimit <= 0m || verifiedDailyLimit < basicDailyLimit)
        {
            throw new FraudDomainException("INVALID_DAILY_LIMIT", "Daily limits must be positive and Verified limit must be >= Basic limit.");
        }

        if (velocityMaxAttempts < 1 || velocityWindowSeconds < 1 || velocityBlockMinutes < 1)
        {
            throw new FraudDomainException("INVALID_VELOCITY_CONFIG", "Velocity attempts, window seconds, and block minutes must all be at least 1.");
        }

        BasicDailyLimit = decimal.Round(basicDailyLimit, 2, MidpointRounding.AwayFromZero);
        VerifiedDailyLimit = decimal.Round(verifiedDailyLimit, 2, MidpointRounding.AwayFromZero);
        MinSinglePayment = decimal.Round(minSinglePayment, 2, MidpointRounding.AwayFromZero);
        MaxSinglePayment = decimal.Round(maxSinglePayment, 2, MidpointRounding.AwayFromZero);
        VelocityMaxAttempts = velocityMaxAttempts;
        VelocityWindowSeconds = velocityWindowSeconds;
        VelocityBlockMinutes = velocityBlockMinutes;
        UpdatedByAccountId = updatedByAccountId;
        UpdatedAtUtc = updatedAtUtc;
    }

    public decimal GetDailyLimit(AccountVerificationTier tier) =>
        tier == AccountVerificationTier.Verified ? VerifiedDailyLimit : BasicDailyLimit;
}
