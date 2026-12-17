using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Application.Abstractions;

public interface IAccountsWalletRepository
{
    Task<Account?> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task<Account?> GetAccountByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken cancellationToken = default);

    Task AddAccountAsync(Account account, CancellationToken cancellationToken = default);

    Task AddAgentProfileAsync(AgentProfile profile, CancellationToken cancellationToken = default);

    Task<Wallet?> GetWalletByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task AddWalletAsync(Wallet wallet, CancellationToken cancellationToken = default);

    Task<WalletBalances> GetLedgerBalancesAsync(Guid walletId, CancellationToken cancellationToken = default);

    Task<WalletHold?> GetHoldByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default);

    Task AddHoldAsync(WalletHold hold, CancellationToken cancellationToken = default);

    Task<LedgerEntry?> GetLedgerEntryByReferenceAsync(string reference, CancellationToken cancellationToken = default);

    Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<LedgerEntry> Items, int TotalCount)> GetLedgerPageAsync(
        Guid walletId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TResult> ExecuteInLockedWalletTransactionAsync<TResult>(
        Guid walletId,
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
