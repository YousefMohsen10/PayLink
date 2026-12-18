using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence.Configurations;

public sealed class FraudConfigurationEntityConfig : IEntityTypeConfiguration<FraudConfiguration>
{
    public void Configure(EntityTypeBuilder<FraudConfiguration> builder)
    {
        builder.ToTable("FraudConfigurations");
        builder.HasKey(config => config.FraudConfigId);
        builder.Property(config => config.BasicDailyLimit).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(config => config.VerifiedDailyLimit).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(config => config.MinSinglePayment).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(config => config.MaxSinglePayment).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(config => config.VelocityMaxAttempts).IsRequired();
        builder.Property(config => config.VelocityWindowSeconds).IsRequired();
        builder.Property(config => config.VelocityBlockMinutes).IsRequired();
        builder.Property(config => config.UpdatedAtUtc).HasColumnType("datetime2").IsRequired();
    }
}
