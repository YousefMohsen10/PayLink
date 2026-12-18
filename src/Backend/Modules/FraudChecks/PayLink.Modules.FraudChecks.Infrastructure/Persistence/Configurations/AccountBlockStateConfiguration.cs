using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence.Configurations;

public sealed class AccountBlockStateConfiguration : IEntityTypeConfiguration<AccountBlockState>
{
    public void Configure(EntityTypeBuilder<AccountBlockState> builder)
    {
        builder.ToTable("AccountBlockStates");
        builder.HasKey(state => state.AccountId);
        builder.Property(state => state.VerificationTier).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(state => state.IsManuallyBlocked).IsRequired();
        builder.Property(state => state.ManualBlockReason).HasMaxLength(500);
        builder.Property(state => state.VelocityBlockedUntilUtc).HasColumnType("datetime2");
        builder.Property(state => state.VelocityBlockReason).HasMaxLength(500);
        builder.Property(state => state.UpdatedAtUtc).HasColumnType("datetime2").IsRequired();
    }
}
