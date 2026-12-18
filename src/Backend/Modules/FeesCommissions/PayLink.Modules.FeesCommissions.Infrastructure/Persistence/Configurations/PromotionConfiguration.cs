using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Configurations;

public sealed class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> builder)
    {
        builder.ToTable("Promotions");
        builder.HasKey(promo => promo.PromotionId);
        builder.Property(promo => promo.BillerCode).HasMaxLength(50).IsRequired();
        builder.Property(promo => promo.PromotionCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(promo => promo.PromotionCode).IsUnique();
        builder.Property(promo => promo.Name).HasMaxLength(150).IsRequired();
        builder.Property(promo => promo.FeeOverrideAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(promo => promo.StartsAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(promo => promo.EndsAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(promo => promo.IsActive).IsRequired();
        builder.HasIndex(promo => new { promo.BillerCode, promo.IsActive });
    }
}
