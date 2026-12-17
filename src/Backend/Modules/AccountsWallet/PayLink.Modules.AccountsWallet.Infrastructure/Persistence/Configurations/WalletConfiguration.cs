using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Configurations;

public sealed class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets");
        builder.HasKey(wallet => wallet.WalletId);
        builder.HasIndex(wallet => wallet.AccountId).IsUnique();
        builder.Property(wallet => wallet.CurrencyCode).HasColumnType("char(3)").HasMaxLength(3).IsRequired();
        builder.Property(wallet => wallet.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(wallet => wallet.RowVersion).IsRowVersion();
        builder.Property(wallet => wallet.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(wallet => wallet.UpdatedAtUtc).HasColumnType("datetime2");
        builder.Metadata.FindNavigation(nameof(Wallet.LedgerEntries))!.SetPropertyAccessMode(PropertyAccessMode.Field);
        builder.Metadata.FindNavigation(nameof(Wallet.Holds))!.SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
