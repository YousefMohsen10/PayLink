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
        // History IDs are assigned by PaymentStateHistory's constructor. Mark the key
        // as client-assigned so EF treats new rows appended to a tracked Payment as
        // Added instead of assuming a non-empty key identifies an existing row.
        builder.Property(h => h.HistoryId).ValueGeneratedNever();
        builder.Property(h => h.PreviousState).HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.NewState).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(h => h.Reason).HasMaxLength(500).IsRequired();
        builder.Property(h => h.ActorType).HasMaxLength(30).IsRequired();
        builder.Property(h => h.ChangedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(h => new { h.PaymentId, h.ChangedAtUtc });
    }
}
