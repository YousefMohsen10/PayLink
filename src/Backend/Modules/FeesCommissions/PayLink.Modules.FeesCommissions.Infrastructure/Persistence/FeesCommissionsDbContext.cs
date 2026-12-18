using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence;

public sealed class FeesCommissionsDbContext(DbContextOptions<FeesCommissionsDbContext> options) : DbContext(options)
{
    public DbSet<FeeRule> FeeRules => Set<FeeRule>();
    public DbSet<FeeTier> FeeTiers => Set<FeeTier>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Commission> Commissions => Set<Commission>();
    public DbSet<FeeSystemSetting> FeeSystemSettings => Set<FeeSystemSetting>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>()
            .HaveConversion<UtcDateTimeOffsetConverter>()
            .HaveColumnType("datetime2");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FeesCommissionsDbContext).Assembly);
    }

    private sealed class UtcDateTimeOffsetConverter() : ValueConverter<DateTimeOffset, DateTime>(
        v => v.UtcDateTime,
        v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));
}
