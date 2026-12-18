using Microsoft.EntityFrameworkCore;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent seed data for the default PayLink §2.6 fee rules and 40% agent commission setting.
/// </summary>
public static class FeesCommissionsSeeder
{
    private static readonly DateTimeOffset SeedTimestampUtc = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    public static async Task SeedAsync(FeesCommissionsDbContext dbContext, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (!await dbContext.FeeSystemSettings.AnyAsync(s => s.SettingKey == FeeSystemSetting.DefaultKey, cancellationToken))
        {
            dbContext.FeeSystemSettings.Add(new FeeSystemSetting(Commission.DefaultAgentCommissionRate, SeedTimestampUtc));
        }

        await EnsureFeeRuleAsync(
            dbContext,
            "ELECTROCO",
            () => FeeRule.CreateFixed(
                "ELECTROCO",
                "ElectroCo Electricity Fixed Fee (2.50 EGP)",
                2.50m,
                SeedTimestampUtc),
            cancellationToken);

        await EnsureFeeRuleAsync(
            dbContext,
            "AQUACO",
            () => FeeRule.CreateFixed(
                "AQUACO",
                "AquaCo Water Fixed Fee (2.50 EGP)",
                2.50m,
                SeedTimestampUtc),
            cancellationToken);

        await EnsureFeeRuleAsync(
            dbContext,
            "TOPUPNET",
            () => FeeRule.CreatePercentage(
                "TOPUPNET",
                "TopUpNet Mobile Percentage Fee (1.5%, min 1.00 EGP)",
                0.0150m,
                minimumFee: 1.00m,
                maximumFee: null,
                effectiveFromUtc: SeedTimestampUtc),
            cancellationToken);

        await EnsureFeeRuleAsync(
            dbContext,
            "NETCO",
            () => FeeRule.CreateTiered(
                "NETCO",
                "NetCo Internet Tiered Fee (2.00 <= 200 EGP, 4.00 > 200 EGP)",
                [
                    (0.01m, 200.00m, 2.00m),
                    (200.01m, null, 4.00m)
                ],
                SeedTimestampUtc),
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureFeeRuleAsync(
        FeesCommissionsDbContext dbContext,
        string billerCode,
        Func<FeeRule> factory,
        CancellationToken cancellationToken)
    {
        if (await dbContext.FeeRules.AnyAsync(r => r.BillerCode == billerCode && r.IsActive, cancellationToken))
        {
            return;
        }

        dbContext.FeeRules.Add(factory());
    }
}
