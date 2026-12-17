using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FeesCommissions.Domain.Entities;

namespace PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Configurations;

public sealed class CommissionConfiguration : IEntityTypeConfiguration<Commission>
{
    public void Configure(EntityTypeBuilder<Commission> builder)
    {
        builder.ToTable("Commissions");
        builder.HasKey(commission => commission.CommissionId);
        builder.HasIndex(commission => commission.PaymentId).IsUnique();
        builder.Property(commission => commission.AgentAccountId).IsRequired();
        builder.Property(commission => commission.CommissionRate).HasColumnType("decimal(5,4)").IsRequired();
        builder.Property(commission => commission.Amount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(commission => commission.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(commission => commission.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(commission => commission.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(commission => commission.PaidAtUtc).HasColumnType("datetime2");
    }
}
