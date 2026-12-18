using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Configurations;

public sealed class FeeSystemSettingConfiguration : IEntityTypeConfiguration<FeeSystemSetting>
{
    public void Configure(EntityTypeBuilder<FeeSystemSetting> builder)
    {
        builder.ToTable("FeeSystemSettings");
        builder.HasKey(setting => setting.SettingKey);
        builder.Property(setting => setting.SettingKey).HasMaxLength(32).IsRequired();
        builder.Property(setting => setting.AgentCommissionRate).HasColumnType("decimal(5,4)").IsRequired();
        builder.Property(setting => setting.UpdatedAtUtc).HasColumnType("datetime2").IsRequired();
    }
}
