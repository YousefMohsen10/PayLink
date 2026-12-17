using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.PaymentProcessing.Domain.Entities;

namespace PayLink.Modules.PaymentProcessing.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.PaymentId);
        builder.Property(p => p.PayerAccountId).IsRequired();
        builder.Property(p => p.WalletId).IsRequired();
        builder.Property(p => p.BillerCode).HasMaxLength(50).IsRequired();
        builder.Property(p => p.ServiceCode).HasMaxLength(50).IsRequired();
        builder.Property(p => p.PaymentReference).HasMaxLength(100).IsRequired();
        builder.HasIndex(p => p.PaymentReference).IsUnique();
        builder.Property(p => p.BillerTransactionReference).HasMaxLength(150);
        builder.Property(p => p.BillAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(p => p.ServiceFee).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(p => p.DiscountAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(p => p.TotalAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(p => p.AgentCommission).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(p => p.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(p => p.State).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.ExternalAckReceived).IsRequired();
        builder.Property(p => p.RetryCount).IsRequired();
        builder.Property(p => p.FailureReason).HasMaxLength(500);
        builder.Property(p => p.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(p => p.UpdatedAtUtc).HasColumnType("datetime2");
        builder.Property(p => p.CompletedAtUtc).HasColumnType("datetime2");
        builder.Ignore(p => p.IsTerminal);

        builder.HasMany(p => p.StateHistory)
            .WithOne()
            .HasForeignKey(h => h.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.StateHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
