using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries", table => table.HasCheckConstraint("CK_LedgerEntries_Amount_Positive", "[Amount] > 0"));
        builder.HasKey(entry => entry.LedgerEntryId);
        builder.HasIndex(entry => new { entry.WalletId, entry.CreatedAtUtc });
        builder.HasIndex(entry => entry.PaymentId);
        builder.HasIndex(entry => entry.Reference).IsUnique();
        builder.Property(entry => entry.EntryType).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(entry => entry.Direction).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(entry => entry.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(entry => entry.CurrencyCode).HasColumnType("char(3)").HasMaxLength(3).IsRequired();
        builder.Property(entry => entry.Reference).HasMaxLength(150).IsRequired();
        builder.Property(entry => entry.Description).HasMaxLength(500).IsRequired();
        builder.Property(entry => entry.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.HasOne(entry => entry.Wallet).WithMany(nameof(Wallet.LedgerEntries)).HasForeignKey(entry => entry.WalletId).OnDelete(DeleteBehavior.Restrict);
    }
}
