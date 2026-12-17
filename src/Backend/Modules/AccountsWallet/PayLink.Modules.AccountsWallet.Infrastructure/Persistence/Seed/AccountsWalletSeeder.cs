using Microsoft.EntityFrameworkCore;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent development seed data for AccountsWallet (Admin, demo Verified Customer, demo Agent + wallets).
/// </summary>
public static class AccountsWalletSeeder
{
    public static readonly Guid AdminAccountId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    public static readonly Guid DemoCustomerAccountId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    public static readonly Guid DemoCustomerWalletId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    public static readonly Guid DemoCustomerTopUpEntryId = Guid.Parse("33333333-3333-3333-3333-333333333302");
    public static readonly Guid DemoAgentAccountId = Guid.Parse("11111111-1111-1111-1111-111111111103");
    public static readonly Guid DemoAgentWalletId = Guid.Parse("22222222-2222-2222-2222-222222222203");
    public static readonly Guid DemoAgentTopUpEntryId = Guid.Parse("33333333-3333-3333-3333-333333333303");

    private static readonly DateTime SeedTimestampUtc = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private const string DefaultDevPasswordPlaceholderHash = "DEV_SEED_PLACEHOLDER_HASH_REPLACE_IN_AUTH";

    public static async Task SeedAsync(
        AccountsWalletDbContext dbContext,
        Func<string, string>? passwordHasher = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        string ResolveHash(string label) =>
            passwordHasher is not null ? passwordHasher(label) : DefaultDevPasswordPlaceholderHash;

        if (!await dbContext.Accounts.AnyAsync(a => a.Email == "admin@paylink.local", cancellationToken))
        {
            var admin = new Account(
                AdminAccountId,
                "PayLink System Admin",
                "admin@paylink.local",
                "+201000000001",
                ResolveHash("admin-seed"),
                AccountRole.Admin,
                SeedTimestampUtc);
            dbContext.Accounts.Add(admin);
        }

        if (!await dbContext.Accounts.AnyAsync(a => a.Email == "sara@paylink.local", cancellationToken))
        {
            var customer = new Account(
                DemoCustomerAccountId,
                "Sara Demo Customer",
                "sara@paylink.local",
                "+201000000002",
                ResolveHash("customer-seed"),
                AccountRole.Customer,
                SeedTimestampUtc);
            dbContext.Accounts.Add(customer);
            dbContext.Wallets.Add(new Wallet(DemoCustomerWalletId, DemoCustomerAccountId, SeedTimestampUtc));
            dbContext.LedgerEntries.Add(new LedgerEntry(
                DemoCustomerTopUpEntryId,
                DemoCustomerWalletId,
                LedgerEntryType.CardTopUp,
                LedgerDirection.Credit,
                2500.00m,
                "SEED-TOPUP-SARA-001",
                SeedTimestampUtc,
                "EGP",
                "Initial development seed wallet funding"));
        }

        if (!await dbContext.Accounts.AnyAsync(a => a.Email == "agent@paylink.local", cancellationToken))
        {
            var agent = new Account(
                DemoAgentAccountId,
                "Cairo Terminal Agent",
                "agent@paylink.local",
                "+201000000003",
                ResolveHash("agent-seed"),
                AccountRole.Agent,
                SeedTimestampUtc);
            dbContext.Accounts.Add(agent);
            dbContext.AgentProfiles.Add(new AgentProfile(
                DemoAgentAccountId,
                "AGT-CAIRO-001",
                "El-Tahrir PayLink Terminal",
                "Downtown Cairo, Egypt",
                0.4000m,
                true,
                SeedTimestampUtc));
            dbContext.Wallets.Add(new Wallet(DemoAgentWalletId, DemoAgentAccountId, SeedTimestampUtc));
            dbContext.LedgerEntries.Add(new LedgerEntry(
                DemoAgentTopUpEntryId,
                DemoAgentWalletId,
                LedgerEntryType.AgentCashTopUp,
                LedgerDirection.Credit,
                10000.00m,
                "SEED-TOPUP-AGENT-001",
                SeedTimestampUtc,
                "EGP",
                "Initial development seed agent terminal float"));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
