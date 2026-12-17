using System.Collections.Concurrent;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using Xunit;

namespace PayLink.UnitTests.AccountsWallet;

public sealed class WalletLedgerAndHoldTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetBalancesAsync_derives_available_and_held_strictly_from_append_only_ledger_entries()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 500.00m);

        var payment1 = Guid.NewGuid();
        var payment2 = Guid.NewGuid();
        var hold2Id = Guid.NewGuid();

        // Active hold on payment2 (150.00) -> Available = 350.00, Held = 150.00
        repo.LedgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(),
            walletId,
            LedgerEntryType.PaymentHold,
            LedgerDirection.Debit,
            150.00m,
            $"HOLD-{payment2:N}",
            NowUtc.UtcDateTime,
            "EGP",
            "Active hold",
            payment2,
            hold2Id));

        // Released hold on payment1 (100.00 hold + 100.00 release = net 0)
        repo.LedgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(),
            walletId,
            LedgerEntryType.PaymentHold,
            LedgerDirection.Debit,
            100.00m,
            $"HOLD-{payment1:N}",
            NowUtc.UtcDateTime,
            "EGP",
            "Released hold",
            payment1));
        repo.LedgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(),
            walletId,
            LedgerEntryType.HoldRelease,
            LedgerDirection.Credit,
            100.00m,
            $"REL-{payment1:N}",
            NowUtc.UtcDateTime,
            "EGP",
            "Release",
            payment1));

        var sut = CreateService(repo);

        var balances = await sut.GetBalancesAsync(accountId);

        Assert.Equal(350.00m, balances.AvailableBalance);
        Assert.Equal(150.00m, balances.HeldBalance);
    }

    [Fact]
    public async Task PlaceHoldAsync_reserves_funds_when_available_balance_is_sufficient()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 400.00m);

        var sut = CreateService(repo);
        var paymentId = Guid.NewGuid();

        var result = await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, paymentId, 352.50m));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Value);
        Assert.Equal(47.50m, result.Value.AvailableBalance);
        Assert.Equal(352.50m, result.Value.HeldBalance);
        Assert.Contains(repo.Holds, h => h.PaymentId == paymentId && h.Status == WalletHoldStatus.Active);
        Assert.Contains(repo.LedgerEntries, e => e.PaymentId == paymentId && e.EntryType == LedgerEntryType.PaymentHold && e.Amount == 352.50m);
    }

    [Fact]
    public async Task PlaceHoldAsync_rejects_when_available_balance_is_insufficient()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 100.00m);

        var sut = CreateService(repo);

        var result = await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, Guid.NewGuid(), 150.00m));

        Assert.False(result.Succeeded);
        Assert.Equal("INSUFFICIENT_FUNDS", result.FailureCode);
        var balances = await sut.GetBalancesAsync(accountId);
        Assert.Equal(100.00m, balances.AvailableBalance);
        Assert.Equal(0.00m, balances.HeldBalance);
    }

    [Fact]
    public async Task Concurrent_holds_when_balance_covers_only_one_never_overspend_or_go_negative_HC4()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 400.00m);

        var sut = CreateService(repo);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task1 = Task.Run(async () =>
        {
            await gate.Task;
            return await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, Guid.NewGuid(), 300.00m));
        });

        var task2 = Task.Run(async () =>
        {
            await gate.Task;
            return await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, Guid.NewGuid(), 300.00m));
        });

        gate.SetResult();
        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Equal(1, results.Count(r => !r.Succeeded && r.FailureCode == "INSUFFICIENT_FUNDS"));

        var finalBalances = await sut.GetBalancesAsync(accountId);
        Assert.Equal(100.00m, finalBalances.AvailableBalance);
        Assert.Equal(300.00m, finalBalances.HeldBalance);
        Assert.True(finalBalances.AvailableBalance >= 0m);
    }

    [Fact]
    public async Task CaptureHoldAsync_finalizes_hold_without_returning_money_to_available_balance()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 500.00m);

        var sut = CreateService(repo);
        var paymentId = Guid.NewGuid();

        await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, paymentId, 352.50m));
        var capture = await sut.CaptureHoldAsync(paymentId);

        Assert.True(capture.Succeeded);
        var balances = await sut.GetBalancesAsync(accountId);
        Assert.Equal(147.50m, balances.AvailableBalance);
        Assert.Equal(0.00m, balances.HeldBalance);
        Assert.Equal(WalletHoldStatus.Captured, repo.Holds.Single(h => h.PaymentId == paymentId).Status);
    }

    [Fact]
    public async Task ReleaseHoldAsync_returns_held_funds_to_available_balance()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 500.00m);

        var sut = CreateService(repo);
        var paymentId = Guid.NewGuid();

        await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, paymentId, 200.00m));
        var release = await sut.ReleaseHoldAsync(paymentId);

        Assert.True(release.Succeeded);
        var balances = await sut.GetBalancesAsync(accountId);
        Assert.Equal(500.00m, balances.AvailableBalance);
        Assert.Equal(0.00m, balances.HeldBalance);
        Assert.Equal(WalletHoldStatus.Released, repo.Holds.Single(h => h.PaymentId == paymentId).Status);
    }

    [Fact]
    public async Task CreditRefundAsync_and_CreditCommissionAsync_append_immutable_credit_entries()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        SeedAccountWithWallet(repo, accountId, walletId, initialBalance: 100.00m);

        var sut = CreateService(repo);

        var refundResult = await sut.CreditRefundAsync(new WalletRefundRequest(Guid.NewGuid(), accountId, 50.00m, "Support approved"));
        var commissionResult = await sut.CreditCommissionAsync(new WalletCommissionRequest(Guid.NewGuid(), accountId, 1.00m, "PLK-001"));

        Assert.True(refundResult.Succeeded);
        Assert.True(commissionResult.Succeeded);

        var balances = await sut.GetBalancesAsync(accountId);
        Assert.Equal(151.00m, balances.AvailableBalance);
        Assert.Equal(0.00m, balances.HeldBalance);
    }

    private static WalletOperationsService CreateService(InMemoryAccountsWalletRepository repo) =>
        new(repo, new FixedClock(NowUtc));

    private static void SeedAccountWithWallet(
        InMemoryAccountsWalletRepository repo,
        Guid accountId,
        Guid walletId,
        decimal initialBalance)
    {
        repo.Accounts.Add(new Account(accountId, "Sara Test", $"sara-{accountId:N}@paylink.local", null, "hash", AccountRole.Customer, NowUtc.UtcDateTime));
        repo.Wallets.Add(new Wallet(walletId, accountId, NowUtc.UtcDateTime));
        if (initialBalance > 0m)
        {
            repo.LedgerEntries.Add(new LedgerEntry(
                Guid.NewGuid(),
                walletId,
                LedgerEntryType.CardTopUp,
                LedgerDirection.Credit,
                initialBalance,
                $"SEED-{walletId:N}",
                NowUtc.UtcDateTime,
                "EGP",
                "Initial seed balance"));
        }
    }

    internal sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    internal sealed class InMemoryAccountsWalletRepository : IAccountsWalletRepository
    {
        private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _walletLocks = new();

        public List<Account> Accounts { get; } = [];
        public List<AgentProfile> AgentProfiles { get; } = [];
        public List<Wallet> Wallets { get; } = [];
        public List<WalletHold> Holds { get; } = [];
        public List<LedgerEntry> LedgerEntries { get; } = [];

        public Task<Account?> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.FirstOrDefault(a => a.AccountId == accountId));

        public Task<Account?> GetAccountByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.FirstOrDefault(a => string.Equals(a.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.Any(a => string.Equals(a.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.Any(a => string.Equals(a.PhoneNumber, phoneNumber, StringComparison.Ordinal)));

        public Task AddAccountAsync(Account account, CancellationToken cancellationToken = default)
        {
            Accounts.Add(account);
            return Task.CompletedTask;
        }

        public Task AddAgentProfileAsync(AgentProfile profile, CancellationToken cancellationToken = default)
        {
            AgentProfiles.Add(profile);
            return Task.CompletedTask;
        }

        public Task<Wallet?> GetWalletByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(Wallets.FirstOrDefault(w => w.AccountId == accountId));

        public Task AddWalletAsync(Wallet wallet, CancellationToken cancellationToken = default)
        {
            Wallets.Add(wallet);
            return Task.CompletedTask;
        }

        public Task<WalletBalances> GetLedgerBalancesAsync(Guid walletId, CancellationToken cancellationToken = default)
        {
            var entries = LedgerEntries.Where(e => e.WalletId == walletId).ToList();

            var credits = entries.Where(e => e.Direction == LedgerDirection.Credit).Sum(e => e.Amount);
            var debits = entries.Where(e => e.Direction == LedgerDirection.Debit && e.EntryType != LedgerEntryType.PaymentCapture).Sum(e => e.Amount);
            var available = credits - debits;

            var holds = entries.Where(e => e.EntryType == LedgerEntryType.PaymentHold).Sum(e => e.Amount);
            var captures = entries.Where(e => e.EntryType == LedgerEntryType.PaymentCapture).Sum(e => e.Amount);
            var releases = entries.Where(e => e.EntryType == LedgerEntryType.HoldRelease).Sum(e => e.Amount);
            var held = holds - captures - releases;

            return Task.FromResult(new WalletBalances(available, held));
        }

        public Task<WalletHold?> GetHoldByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
            => Task.FromResult(Holds.FirstOrDefault(h => h.PaymentId == paymentId));

        public Task AddHoldAsync(WalletHold hold, CancellationToken cancellationToken = default)
        {
            Holds.Add(hold);
            return Task.CompletedTask;
        }

        public Task<LedgerEntry?> GetLedgerEntryByReferenceAsync(string reference, CancellationToken cancellationToken = default)
            => Task.FromResult(LedgerEntries.FirstOrDefault(e => e.Reference == reference));

        public Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
        {
            LedgerEntries.Add(entry);
            return Task.CompletedTask;
        }

        public Task<(IReadOnlyList<LedgerEntry> Items, int TotalCount)> GetLedgerPageAsync(
            Guid walletId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var ordered = LedgerEntries
                .Where(e => e.WalletId == walletId)
                .OrderByDescending(e => e.CreatedAtUtc)
                .ThenBy(e => e.LedgerEntryId)
                .ToList();

            var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Task.FromResult<(IReadOnlyList<LedgerEntry>, int)>((items, ordered.Count));
        }

        public async Task<TResult> ExecuteInLockedWalletTransactionAsync<TResult>(
            Guid walletId,
            Func<CancellationToken, Task<TResult>> action,
            CancellationToken cancellationToken = default)
        {
            var gate = _walletLocks.GetOrAdd(walletId, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(cancellationToken);
            try
            {
                return await action(cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
