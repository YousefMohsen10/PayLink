using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class AccountsWalletPersistenceModelTests
{
    [Fact]
    public void Wallet_model_preserves_ledger_derived_balance_and_concurrency_requirements()
    {
        using var context = CreateContext();

        var wallet = context.Model.FindEntityType(typeof(Wallet))!;
        var ledgerEntry = context.Model.FindEntityType(typeof(LedgerEntry))!;

        Assert.Null(wallet.FindProperty("AvailableBalance"));
        Assert.Null(wallet.FindProperty("HeldBalance"));
        Assert.True(wallet.FindProperty(nameof(Wallet.RowVersion))!.IsConcurrencyToken);
        Assert.Equal("decimal(18,2)", ledgerEntry.FindProperty(nameof(LedgerEntry.Amount))!.GetColumnType());
    }

    [Fact]
    public void Accounts_and_wallets_have_the_required_unique_indexes()
    {
        using var context = CreateContext();

        var account = context.Model.FindEntityType(typeof(Account))!;
        var agentProfile = context.Model.FindEntityType(typeof(AgentProfile))!;
        var wallet = context.Model.FindEntityType(typeof(Wallet))!;
        var ledgerEntry = context.Model.FindEntityType(typeof(LedgerEntry))!;

        Assert.NotNull(account.FindProperty(nameof(Account.FullName)));
        Assert.NotNull(account.FindProperty(nameof(Account.BlockedUntilUtc)));
        Assert.NotNull(wallet.FindProperty(nameof(Wallet.CurrencyCode)));
        Assert.Contains(account.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(Account.Email));
        Assert.Contains(account.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(Account.PhoneNumber));
        Assert.Contains(agentProfile.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(AgentProfile.AgentCode));
        Assert.Contains(wallet.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(Wallet.AccountId));
        Assert.Contains(ledgerEntry.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == nameof(LedgerEntry.Reference));
    }

    private static AccountsWalletDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AccountsWalletDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        return new AccountsWalletDbContext(options);
    }
}
