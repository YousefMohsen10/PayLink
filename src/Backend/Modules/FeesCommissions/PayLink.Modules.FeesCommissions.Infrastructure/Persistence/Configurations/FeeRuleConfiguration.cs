using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Configurations;

public sealed class FeeRuleConfiguration : IEntityTypeConfiguration<FeeRule>
{
    public void Configure(EntityTypeBuilder<FeeRule> builder)
    {
        builder.ToTable("FeeRules");
        builder.HasKey(rule => rule.FeeRuleId);
        builder.Property(rule => rule.BillerCode).HasMaxLength(50).IsRequired();
        builder.Property(rule => rule.Name).HasMaxLength(150).IsRequired();
        builder.Property(rule => rule.FeeType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(rule => rule.FixedAmount).HasColumnType("decimal(18,2)");
        builder.Property(rule => rule.PercentageRate).HasColumnType("decimal(5,4)");
        builder.Property(rule => rule.MinimumFee).HasColumnType("decimal(18,2)");
        builder.Property(rule => rule.MaximumFee).HasColumnType("decimal(18,2)");
        builder.Property(rule => rule.IsActive).IsRequired();
        builder.Property(rule => rule.EffectiveFromUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(rule => rule.EffectiveToUtc).HasColumnType("datetime2");
        builder.HasIndex(rule => new { rule.BillerCode, rule.IsActive });

        builder.HasMany(rule => rule.Tiers)
            .WithOne()
            .HasForeignKey(tier => tier.FeeRuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(rule => rule.Tiers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
