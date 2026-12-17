using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.DTOs;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using PayLink.Modules.AccountsWallet.Domain.Exceptions;

namespace PayLink.Modules.AccountsWallet.Application.Services;

public sealed class AccountAuthService(
    IAccountsWalletRepository repository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public async Task<AuthTokenResponseDto> RegisterAsync(
        RegisterAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.FullName))
        {
            throw new AccountsWalletDomainException("INVALID_FULL_NAME", "Full name is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            throw new AccountsWalletDomainException("INVALID_EMAIL", "Email is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
        {
            throw new AccountsWalletDomainException("WEAK_PASSWORD", "Password must be at least 8 characters long.");
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await repository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new AccountsWalletDomainException("EMAIL_ALREADY_EXISTS", $"An account with email '{normalizedEmail}' already exists.");
        }

        var phone = string.IsNullOrWhiteSpace(command.PhoneNumber) ? null : command.PhoneNumber.Trim();
        if (phone is not null && await repository.PhoneNumberExistsAsync(phone, cancellationToken))
        {
            throw new AccountsWalletDomainException("PHONE_ALREADY_EXISTS", $"Phone number '{phone}' is already registered.");
        }

        var role = ResolveRegistrationRole(command.Role);
        var nowUtc = dateTimeProvider.UtcNow;
        var passwordHash = passwordHasher.Hash(command.Password);

        var account = new Account(
            Guid.NewGuid(),
            command.FullName.Trim(),
            normalizedEmail,
            phone,
            passwordHash,
            role,
            nowUtc.UtcDateTime);

        var wallet = new Wallet(Guid.NewGuid(), account.AccountId, nowUtc.UtcDateTime);

        await repository.AddAccountAsync(account, cancellationToken);
        await repository.AddWalletAsync(wallet, cancellationToken);

        if (role == AccountRole.Agent)
        {
            var businessName = string.IsNullOrWhiteSpace(command.StoreName) ? command.FullName.Trim() : command.StoreName.Trim();
            var agentCode = $"AGT-{account.AccountId.ToString("N")[..8].ToUpperInvariant()}";
            var profile = new AgentProfile(
                account.AccountId,
                agentCode,
                businessName,
                command.StoreAddress?.Trim(),
                0.4000m,
                commissionEligible: true,
                nowUtc.UtcDateTime);
            await repository.AddAgentProfileAsync(profile, cancellationToken);
        }

        await repository.SaveChangesAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    account.AccountId,
                    account.Role.ToString(),
                    "AccountRegistered",
                    "Account",
                    account.AccountId.ToString(),
                    null,
                    $"{{\"email\":\"{account.Email}\",\"role\":\"{account.Role}\",\"tier\":\"{account.VerificationTier}\"}}",
                    nowUtc),
                cancellationToken);
        }

        var (token, expiresAtUtc) = jwtTokenGenerator.GenerateToken(account);
        return new AuthTokenResponseDto(
            account.AccountId,
            account.Email,
            account.FullName,
            account.Role.ToString(),
            account.VerificationTier.ToString(),
            token,
            expiresAtUtc);
    }

    public async Task<AuthTokenResponseDto> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.Password))
        {
            throw new AccountsWalletDomainException("INVALID_CREDENTIALS", "Email and password are required.");
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var account = await repository.GetAccountByEmailAsync(normalizedEmail, cancellationToken);
        if (account is null || !passwordHasher.Verify(command.Password, account.PasswordHash))
        {
            throw new AccountsWalletDomainException("INVALID_CREDENTIALS", "Invalid email or password.");
        }

        if (account.Status == AccountStatus.Disabled)
        {
            throw new AccountsWalletDomainException("ACCOUNT_DISABLED", "This account has been disabled.");
        }

        var (token, expiresAtUtc) = jwtTokenGenerator.GenerateToken(account);
        return new AuthTokenResponseDto(
            account.AccountId,
            account.Email,
            account.FullName,
            account.Role.ToString(),
            account.VerificationTier.ToString(),
            token,
            expiresAtUtc);
    }

    public async Task<AccountSummaryDto> VerifyAccountAsync(
        Guid targetAccountId,
        Guid adminAccountId,
        string adminRole,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(adminRole, AccountRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase)
            && !string.Equals(adminRole, "Administrator", StringComparison.OrdinalIgnoreCase))
        {
            throw new AccountsWalletDomainException("FORBIDDEN", "Only an administrator can upgrade account verification tier.");
        }

        var account = await repository.GetAccountByIdAsync(targetAccountId, cancellationToken)
            ?? throw new AccountsWalletDomainException("ACCOUNT_NOT_FOUND", $"Account '{targetAccountId}' was not found.");

        var nowUtc = dateTimeProvider.UtcNow;
        var beforeTier = account.VerificationTier.ToString();
        account.Verify(nowUtc.UtcDateTime);
        await repository.SaveChangesAsync(cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    adminAccountId,
                    "Admin",
                    "AccountVerified",
                    "Account",
                    account.AccountId.ToString(),
                    beforeTier,
                    account.VerificationTier.ToString(),
                    nowUtc),
                cancellationToken);
        }

        return new AccountSummaryDto(
            account.AccountId,
            account.FullName,
            account.Email,
            account.PhoneNumber,
            account.Role.ToString(),
            account.VerificationTier.ToString(),
            account.Status.ToString(),
            account.CreatedAtUtc);
    }

    private static AccountRole ResolveRegistrationRole(string? roleText)
    {
        if (string.IsNullOrWhiteSpace(roleText) || string.Equals(roleText.Trim(), "Customer", StringComparison.OrdinalIgnoreCase))
        {
            return AccountRole.Customer;
        }

        if (string.Equals(roleText.Trim(), "Agent", StringComparison.OrdinalIgnoreCase))
        {
            return AccountRole.Agent;
        }

        throw new AccountsWalletDomainException("ROLE_NOT_SELF_ASSIGNABLE", "Public registration only supports Customer or Agent roles.");
    }
}
