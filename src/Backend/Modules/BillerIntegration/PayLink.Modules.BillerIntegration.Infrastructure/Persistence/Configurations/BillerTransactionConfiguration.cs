using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence.Configurations;

public sealed class BillerTransactionConfiguration : IEntityTypeConfiguration<BillerTransaction>
{
    public void Configure(EntityTypeBuilder<BillerTransaction> builder)
    {
        builder.ToTable("BillerTransactions", table => table.HasCheckConstraint("CK_BillerTransactions_Amount_Positive", "[BillAmount] > 0"));
        builder.HasKey(tx => tx.BillerTransactionId);
        builder.Property(tx => tx.PaymentReference).HasMaxLength(100).IsRequired();
        builder.HasIndex(tx => tx.PaymentReference).IsUnique();
        builder.Property(tx => tx.BillerCode).HasMaxLength(50).IsRequired();
        builder.Property(tx => tx.ServiceCode).HasMaxLength(50).IsRequired();
        builder.Property(tx => tx.AdapterKey).HasMaxLength(100).IsRequired();
        builder.Property(tx => tx.BillAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(tx => tx.CurrencyCode).HasColumnType("char(3)").HasMaxLength(3).IsRequired();
        builder.Property(tx => tx.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(tx => tx.BillerReference).HasMaxLength(150);
        builder.Property(tx => tx.LastError).HasMaxLength(500);
        builder.Property(tx => tx.NextRetryAtUtc).HasColumnType("datetime2");
        builder.Property(tx => tx.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(tx => tx.UpdatedAtUtc).HasColumnType("datetime2");
        builder.HasIndex(tx => new { tx.Status, tx.NextRetryAtUtc });
        builder.Metadata.FindNavigation(nameof(BillerTransaction.RetrySchedules))!.SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
