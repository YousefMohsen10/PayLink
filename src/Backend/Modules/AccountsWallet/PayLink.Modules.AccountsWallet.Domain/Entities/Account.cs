namespace PayLink.Modules.AccountsWallet.Domain.Entities;

public sealed class Account
{
    private Account() { }

    public Account(Guid accountId, string email, string passwordHash, AccountRole role, DateTime createdAtUtc)
        : this(accountId, email, email, null, passwordHash, role, createdAtUtc)
    {
    }

    public Account(
        Guid accountId,
        string fullName,
        string email,
        string? phoneNumber,
        string passwordHash,
        AccountRole role,
        DateTime createdAtUtc)
    {
        Ensure.NotEmpty(accountId, nameof(accountId));
        Ensure.NotBlank(fullName, nameof(fullName));
        Ensure.NotBlank(email, nameof(email));
        Ensure.NotBlank(passwordHash, nameof(passwordHash));

        AccountId = accountId;
        FullName = fullName.Trim();
        Email = email.Trim();
        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        PasswordHash = passwordHash;
        Role = role;
        VerificationTier = VerificationTier.Basic;
        Status = AccountStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid AccountId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string? PhoneNumber { get; private set; }
    public AccountRole Role { get; private set; }
    public VerificationTier VerificationTier { get; private set; }
    public AccountStatus Status { get; private set; }
    public DateTime? BlockedUntilUtc { get; private set; }
    public string? BlockReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public AgentProfile? AgentProfile { get; private set; }
    public Wallet? Wallet { get; private set; }

    public void Verify(DateTime utcNow)
    {
        if (Status == AccountStatus.Disabled)
        {
            throw new Exceptions.AccountsWalletDomainException("ACCOUNT_DISABLED", "Disabled accounts cannot be verified.");
        }

        VerificationTier = VerificationTier.Verified;
        UpdatedAtUtc = utcNow;
    }

    public void Block(DateTime? blockedUntilUtc, string reason, DateTime utcNow)
    {
        Ensure.NotBlank(reason, nameof(reason));

        Status = AccountStatus.Blocked;
        BlockedUntilUtc = blockedUntilUtc;
        BlockReason = reason.Trim();
        UpdatedAtUtc = utcNow;
    }

    public void Unblock(DateTime utcNow)
    {
        Status = AccountStatus.Active;
        BlockedUntilUtc = null;
        BlockReason = null;
        UpdatedAtUtc = utcNow;
    }
}

internal static class Ensure
{
    public static void NotEmpty(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new Exceptions.AccountsWalletDomainException("INVALID_IDENTIFIER", $"{parameterName} must not be empty.");
        }
    }

    public static void NotBlank(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new Exceptions.AccountsWalletDomainException("REQUIRED_VALUE", $"{parameterName} is required.");
        }
    }

    public static void Positive(decimal value, string parameterName)
    {
        if (value <= 0m)
        {
            throw new Exceptions.AccountsWalletDomainException("INVALID_AMOUNT", $"{parameterName} must be greater than zero.");
        }
    }
}

public enum AccountRole { Customer, Agent, Support, Admin }
public enum VerificationTier { Basic, Verified }
public enum AccountStatus { Active, Blocked, Disabled }
