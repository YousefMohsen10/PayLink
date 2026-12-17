using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Configurations;

public sealed class WalletHoldConfiguration : IEntityTypeConfiguration<WalletHold>
{
    public void Configure(EntityTypeBuilder<WalletHold> builder)
    {
        builder.ToTable("WalletHolds", table => table.HasCheckConstraint("CK_WalletHolds_Amount_Positive", "[Amount] > 0"));
        builder.HasKey(hold => hold.WalletHoldId);
        builder.HasIndex(hold => new { hold.WalletId, hold.PaymentId }).IsUnique();
        builder.Property(hold => hold.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(hold => hold.CurrencyCode).HasColumnType("char(3)").HasMaxLength(3).IsRequired();
        builder.Property(hold => hold.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(hold => hold.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(hold => hold.ResolvedAtUtc).HasColumnType("datetime2");
        builder.Property(hold => hold.CapturedAtUtc).HasColumnType("datetime2");
        builder.HasOne(hold => hold.Wallet).WithMany(nameof(Wallet.Holds)).HasForeignKey(hold => hold.WalletId).OnDelete(DeleteBehavior.Restrict);
    }
}
