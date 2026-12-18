using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Accounts");
        builder.HasKey(account => account.AccountId);
        builder.Property(account => account.FullName).HasMaxLength(200).IsRequired();
        builder.Property(account => account.Email).HasMaxLength(256).IsRequired();
        builder.HasIndex(account => account.Email).IsUnique();
        builder.Property(account => account.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(account => account.PhoneNumber).HasMaxLength(32);
        builder.HasIndex(account => account.PhoneNumber).IsUnique().HasFilter("[PhoneNumber] IS NOT NULL");
        builder.Property(account => account.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(account => account.VerificationTier).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(account => account.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(account => account.BlockedUntilUtc).HasColumnType("datetime2");
        builder.Property(account => account.BlockReason).HasMaxLength(500);
        builder.Property(account => account.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(account => account.UpdatedAtUtc).HasColumnType("datetime2");
        builder.HasOne(account => account.AgentProfile).WithOne(profile => profile.Account).HasForeignKey<AgentProfile>(profile => profile.AccountId);
        builder.HasOne(account => account.Wallet).WithOne(wallet => wallet.Account).HasForeignKey<Wallet>(wallet => wallet.AccountId);
    }
}
