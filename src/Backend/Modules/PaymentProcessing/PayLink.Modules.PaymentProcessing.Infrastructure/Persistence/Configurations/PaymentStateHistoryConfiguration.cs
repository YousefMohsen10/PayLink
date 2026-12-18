using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.PaymentProcessing.Domain.Entities;

namespace PayLink.Modules.PaymentProcessing.Infrastructure.Persistence.Configurations;

public sealed class PaymentStateHistoryConfiguration : IEntityTypeConfiguration<PaymentStateHistory>
{
    public void Configure(EntityTypeBuilder<PaymentStateHistory> builder)
    {
        builder.ToTable("PaymentStateHistories");
        builder.HasKey(h => h.HistoryId);
        builder.Property(h => h.PreviousState).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.NewState).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(h => h.Reason).HasMaxLength(500).IsRequired();
        builder.Property(h => h.ActorType).HasMaxLength(30).IsRequired();
        builder.Property(h => h.ChangedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(h => new { h.PaymentId, h.ChangedAtUtc });
    }
}
