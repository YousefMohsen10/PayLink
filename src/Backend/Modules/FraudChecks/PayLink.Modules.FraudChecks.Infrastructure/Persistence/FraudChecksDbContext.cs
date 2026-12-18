using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence;

public sealed class FraudChecksDbContext(DbContextOptions<FraudChecksDbContext> options) : DbContext(options)
{
    public DbSet<FraudConfiguration> FraudConfigurations => Set<FraudConfiguration>();
    public DbSet<AccountBlockState> AccountBlockStates => Set<AccountBlockState>();
    public DbSet<FraudPaymentAttempt> FraudPaymentAttempts => Set<FraudPaymentAttempt>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>()
            .HaveConversion<UtcDateTimeOffsetConverter>()
            .HaveColumnType("datetime2");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FraudChecksDbContext).Assembly);
    }

    private sealed class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTime>(
        v => v.UtcDateTime,
        v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));
}
