using Microsoft.EntityFrameworkCore;
using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent seed data for the default PayLink §2.6 fraud limits and velocity configuration.
/// </summary>
public static class FraudChecksSeeder
{
    private static readonly DateTimeOffset SeedTimestampUtc = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    public static async Task SeedAsync(FraudChecksDbContext dbContext, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        if (await dbContext.FraudConfigurations.AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.FraudConfigurations.Add(FraudConfiguration.CreateDefault(SeedTimestampUtc));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
