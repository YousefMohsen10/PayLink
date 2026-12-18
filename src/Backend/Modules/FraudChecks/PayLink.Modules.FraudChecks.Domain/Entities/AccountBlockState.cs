using PayLink.Modules.FraudChecks.Domain.Enums;
using PayLink.Modules.FraudChecks.Domain.Exceptions;

namespace PayLink.Modules.FraudChecks.Domain.Entities;

public sealed class AccountBlockState
{
    public Guid AccountId { get; private set; }
    public AccountVerificationTier VerificationTier { get; private set; }
    public bool IsManuallyBlocked { get; private set; }
    public string? ManualBlockReason { get; private set; }
    public DateTimeOffset? VelocityBlockedUntilUtc { get; private set; }
    public string? VelocityBlockReason { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private AccountBlockState()
    {
    }

    public AccountBlockState(Guid accountId, DateTimeOffset createdAtUtc, AccountVerificationTier tier = AccountVerificationTier.Basic)
    {
        if (accountId == Guid.Empty)
        {
            throw new FraudDomainException("INVALID_ACCOUNT_ID", "Account ID is required.");
        }

        AccountId = accountId;
        VerificationTier = tier;
        UpdatedAtUtc = createdAtUtc;
    }

    public bool IsCurrentlyBlocked(DateTimeOffset utcNow) =>
        IsManuallyBlocked || (VelocityBlockedUntilUtc.HasValue && utcNow < VelocityBlockedUntilUtc.Value);

    public void ApplyVelocityBlock(DateTimeOffset blockedUntilUtc, string reason, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FraudDomainException("BLOCK_REASON_REQUIRED", "A reason is required when blocking an account.");
        }

        VelocityBlockedUntilUtc = blockedUntilUtc;
        VelocityBlockReason = reason.Trim();
        UpdatedAtUtc = nowUtc;
    }

    public void BlockManually(string reason, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FraudDomainException("BLOCK_REASON_REQUIRED", "Support must supply a mandatory reason when blocking an account.");
        }

        IsManuallyBlocked = true;
        ManualBlockReason = reason.Trim();
        UpdatedAtUtc = nowUtc;
    }

    public void UnblockManually(string reason, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new FraudDomainException("UNBLOCK_REASON_REQUIRED", "Support must supply a mandatory reason when unblocking an account.");
        }

        IsManuallyBlocked = false;
        ManualBlockReason = null;
        VelocityBlockedUntilUtc = null;
        VelocityBlockReason = null;
        UpdatedAtUtc = nowUtc;
    }

    public void SetVerificationTier(AccountVerificationTier tier, DateTimeOffset nowUtc)
    {
        VerificationTier = tier;
        UpdatedAtUtc = nowUtc;
    }
}
