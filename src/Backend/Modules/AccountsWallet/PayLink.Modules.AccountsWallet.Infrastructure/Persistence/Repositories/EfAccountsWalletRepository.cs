using System.Data;
using Microsoft.EntityFrameworkCore;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Repositories;

public sealed class EfAccountsWalletRepository(AccountsWalletDbContext dbContext) : IAccountsWalletRepository
{
    public Task<Account?> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default)
        => dbContext.Accounts.FirstOrDefaultAsync(a => a.AccountId == accountId, cancellationToken);

    public Task<Account?> GetAccountByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => dbContext.Accounts.FirstOrDefaultAsync(a => a.Email == normalizedEmail, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
        => dbContext.Accounts.AnyAsync(a => a.Email == normalizedEmail, cancellationToken);

    public Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken cancellationToken = default)
        => dbContext.Accounts.AnyAsync(a => a.PhoneNumber == phoneNumber, cancellationToken);

    public async Task AddAccountAsync(Account account, CancellationToken cancellationToken = default)
        => await dbContext.Accounts.AddAsync(account, cancellationToken);

    public async Task AddAgentProfileAsync(AgentProfile profile, CancellationToken cancellationToken = default)
        => await dbContext.AgentProfiles.AddAsync(profile, cancellationToken);

    public Task<Wallet?> GetWalletByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default)
        => dbContext.Wallets.FirstOrDefaultAsync(w => w.AccountId == accountId, cancellationToken);

    public async Task AddWalletAsync(Wallet wallet, CancellationToken cancellationToken = default)
        => await dbContext.Wallets.AddAsync(wallet, cancellationToken);

    public async Task<WalletBalances> GetLedgerBalancesAsync(Guid walletId, CancellationToken cancellationToken = default)
    {
        var credits = await dbContext.LedgerEntries
            .Where(e => e.WalletId == walletId && e.Direction == LedgerDirection.Credit)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;

        var nonCaptureDebits = await dbContext.LedgerEntries
            .Where(e => e.WalletId == walletId
                && e.Direction == LedgerDirection.Debit
                && e.EntryType != LedgerEntryType.PaymentCapture)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;

        var holds = await dbContext.LedgerEntries
            .Where(e => e.WalletId == walletId && e.EntryType == LedgerEntryType.PaymentHold)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;

        var captures = await dbContext.LedgerEntries
            .Where(e => e.WalletId == walletId && e.EntryType == LedgerEntryType.PaymentCapture)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;

        var releases = await dbContext.LedgerEntries
            .Where(e => e.WalletId == walletId && e.EntryType == LedgerEntryType.HoldRelease)
            .SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;

        var available = decimal.Round(credits - nonCaptureDebits, 2, MidpointRounding.AwayFromZero);
        var held = decimal.Round(holds - captures - releases, 2, MidpointRounding.AwayFromZero);

        return new WalletBalances(available, held);
    }

    public Task<WalletHold?> GetHoldByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
        => dbContext.WalletHolds.FirstOrDefaultAsync(h => h.PaymentId == paymentId, cancellationToken);

    public async Task AddHoldAsync(WalletHold hold, CancellationToken cancellationToken = default)
        => await dbContext.WalletHolds.AddAsync(hold, cancellationToken);

    public Task<LedgerEntry?> GetLedgerEntryByReferenceAsync(string reference, CancellationToken cancellationToken = default)
        => dbContext.LedgerEntries.FirstOrDefaultAsync(e => e.Reference == reference, cancellationToken);

    public async Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
        => await dbContext.LedgerEntries.AddAsync(entry, cancellationToken);

    public async Task<(IReadOnlyList<LedgerEntry> Items, int TotalCount)> GetLedgerPageAsync(
        Guid walletId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.LedgerEntries
            .AsNoTracking()
            .Where(e => e.WalletId == walletId);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.CreatedAtUtc)
            .ThenBy(e => e.LedgerEntryId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<TResult> ExecuteInLockedWalletTransactionAsync<TResult>(
        Guid walletId,
        Func<CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is not null)
        {
            return await action(cancellationToken);
        }

        var isSqlServer = dbContext.Database.IsSqlServer();
        await using var transaction = isSqlServer
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            if (isSqlServer)
            {
                await dbContext.Database.ExecuteSqlRawAsync(
                    "SELECT [WalletId] FROM [Wallets] WITH (UPDLOCK, ROWLOCK) WHERE [WalletId] = {0}",
                    [walletId],
                    cancellationToken);
            }

            var result = await action(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);
}
