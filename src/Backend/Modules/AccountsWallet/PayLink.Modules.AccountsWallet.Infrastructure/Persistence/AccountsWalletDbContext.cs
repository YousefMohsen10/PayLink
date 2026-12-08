using Microsoft.EntityFrameworkCore;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence;

public sealed class AccountsWalletDbContext(DbContextOptions<AccountsWalletDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AgentProfile> AgentProfiles => Set<AgentProfile>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<WalletHold> WalletHolds => Set<WalletHold>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountsWalletDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureLedgerEntriesAreAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureLedgerEntriesAreAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnsureLedgerEntriesAreAppendOnly()
    {
        var invalidEntry = ChangeTracker.Entries<LedgerEntry>()
            .FirstOrDefault(entry => entry.State is EntityState.Modified or EntityState.Deleted);

        if (invalidEntry is not null)
        {
            throw new InvalidOperationException("Ledger entries are append-only and cannot be updated or deleted.");
        }
    }
}
