using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.DTOs;

namespace PayLink.Modules.AccountsWallet.Application.Services;

public sealed class AccountAuthService(
    IAccountsWalletRepository repository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public Task<AuthTokenResponseDto> RegisterAsync(
        RegisterAccountCommand command,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<AuthTokenResponseDto> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<AccountSummaryDto> VerifyAccountAsync(
        Guid targetAccountId,
        Guid adminAccountId,
        string adminRole,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
