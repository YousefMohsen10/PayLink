using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Configurations;

public sealed class FeeTierConfiguration : IEntityTypeConfiguration<FeeTier>
{
    public void Configure(EntityTypeBuilder<FeeTier> builder)
    {
        builder.ToTable("FeeTiers");
        builder.HasKey(tier => tier.FeeTierId);
        builder.Property(tier => tier.MinimumAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(tier => tier.MaximumAmount).HasColumnType("decimal(18,2)");
        builder.Property(tier => tier.FeeAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(tier => tier.PercentageRate).HasColumnType("decimal(5,4)");
    }
}
