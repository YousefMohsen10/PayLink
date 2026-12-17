using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.DTOs;

namespace PayLink.Modules.AccountsWallet.Application.Services;

public sealed class WalletQueryAndTopUpService(
    IAccountsWalletRepository repository,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public Task<WalletSummaryDto> GetMyWalletSummaryAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<PagedLedgerResponseDto> GetMyLedgerAsync(
        Guid accountId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TopUpResponseDto> TopUpByCardAsync(
        Guid accountId,
        CardTopUpCommand command,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TopUpResponseDto> AgentCashTopUpAsync(
        Guid targetAccountId,
        Guid agentAccountId,
        AgentCashTopUpCommand command,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
