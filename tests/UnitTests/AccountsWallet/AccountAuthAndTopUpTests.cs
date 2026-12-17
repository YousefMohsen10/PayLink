using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.DTOs;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using Xunit;
using static PayLink.UnitTests.AccountsWallet.WalletLedgerAndHoldTests;

namespace PayLink.UnitTests.AccountsWallet;

public sealed class AccountAuthAndTopUpTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RegisterAsync_creates_Basic_customer_account_and_wallet_with_hashed_password()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var hasher = new StubPasswordHasher();
        var jwt = new StubJwtGenerator();
        var auth = new AccountAuthService(repo, hasher, jwt, new FixedClock(NowUtc));

        var result = await auth.RegisterAsync(new RegisterAccountCommand(
            "Sara Ahmed",
            "sara@example.com",
            "+201012345678",
            "StrongPass!123"));

        Assert.Equal("sara@example.com", result.Email);
        Assert.Equal("Customer", result.Role);
        Assert.Equal("Basic", result.VerificationTier);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));

        var account = repo.Accounts.Single();
        Assert.NotEqual("StrongPass!123", account.PasswordHash);
        Assert.Single(repo.Wallets, w => w.AccountId == account.AccountId);
    }

    [Fact]
    public async Task VerifyAccountAsync_upgrades_Basic_account_to_Verified()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var customerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        repo.Accounts.Add(new Account(customerId, "Sara", "sara@example.com", null, "hash", AccountRole.Customer, NowUtc.UtcDateTime));

        var auth = new AccountAuthService(repo, new StubPasswordHasher(), new StubJwtGenerator(), new FixedClock(NowUtc));

        var summary = await auth.VerifyAccountAsync(customerId, adminId, "Admin");

        Assert.Equal(VerificationTier.Verified.ToString(), summary.VerificationTier);
        Assert.Equal(VerificationTier.Verified, repo.Accounts.Single().VerificationTier);
    }

    [Fact]
    public async Task TopUpByCardAsync_and_AgentCashTopUpAsync_append_ledger_entries_and_respect_idempotency()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var agentId = Guid.NewGuid();
        repo.Accounts.Add(new Account(accountId, "Sara", "sara@example.com", null, "hash", AccountRole.Customer, NowUtc.UtcDateTime));
        repo.Wallets.Add(new Wallet(walletId, accountId, NowUtc.UtcDateTime));

        var sut = new WalletQueryAndTopUpService(repo, new FixedClock(NowUtc));

        var first = await sut.TopUpByCardAsync(accountId, new CardTopUpCommand(250.00m, "topup-key-1", "4242"));
        var replay = await sut.TopUpByCardAsync(accountId, new CardTopUpCommand(250.00m, "topup-key-1", "4242"));
        var agentTopUp = await sut.AgentCashTopUpAsync(accountId, agentId, new AgentCashTopUpCommand(150.00m, "agent-key-1", "RCP-9"));

        Assert.False(first.IsIdempotentReplay);
        Assert.True(replay.IsIdempotentReplay);
        Assert.Equal(first.LedgerEntryId, replay.LedgerEntryId);
        Assert.Equal(400.00m, agentTopUp.AvailableBalance);
        Assert.Equal(2, repo.LedgerEntries.Count);
    }

    [Fact]
    public async Task GetMyLedgerAsync_returns_paginated_entries_with_ledger_derived_balances()
    {
        var repo = new InMemoryAccountsWalletRepository();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        repo.Accounts.Add(new Account(accountId, "Sara", "sara@example.com", null, "hash", AccountRole.Customer, NowUtc.UtcDateTime));
        repo.Wallets.Add(new Wallet(walletId, accountId, NowUtc.UtcDateTime));

        for (var i = 1; i <= 5; i++)
        {
            repo.LedgerEntries.Add(new LedgerEntry(
                Guid.NewGuid(),
                walletId,
                LedgerEntryType.CardTopUp,
                LedgerDirection.Credit,
                100.00m,
                $"TOPUP-{i}",
                NowUtc.UtcDateTime.AddMinutes(i),
                "EGP",
                $"Top-up #{i}"));
        }

        var sut = new WalletQueryAndTopUpService(repo, new FixedClock(NowUtc));

        var page1 = await sut.GetMyLedgerAsync(accountId, page: 1, pageSize: 2);

        Assert.Equal(2, page1.Items.Count);
        Assert.Equal(5, page1.TotalCount);
        Assert.Equal(500.00m, page1.AvailableBalance);
        Assert.Equal(0.00m, page1.HeldBalance);
    }

    private sealed class StubPasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"HASHED::{password}";
        public bool Verify(string password, string passwordHash) => passwordHash == $"HASHED::{password}";
    }

    private sealed class StubJwtGenerator : IJwtTokenGenerator
    {
        public (string AccessToken, DateTimeOffset ExpiresAtUtc) GenerateToken(Account account) =>
            ($"token-{account.AccountId}", NowUtc.AddHours(1));
    }
}
