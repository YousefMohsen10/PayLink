using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Configurations;

public sealed class AgentProfileConfiguration : IEntityTypeConfiguration<AgentProfile>
{
    public void Configure(EntityTypeBuilder<AgentProfile> builder)
    {
        builder.ToTable("AgentProfiles");
        builder.HasKey(profile => profile.AccountId);
        builder.Property(profile => profile.AgentCode).HasMaxLength(50).IsRequired();
        builder.HasIndex(profile => profile.AgentCode).IsUnique().HasFilter("[AgentCode] <> ''");
        builder.Property(profile => profile.BusinessName).HasMaxLength(200).IsRequired();
        builder.Property(profile => profile.StoreName).HasMaxLength(200).IsRequired();
        builder.Property(profile => profile.StoreAddress).HasMaxLength(500);
        builder.Property(profile => profile.CommissionRate).HasPrecision(5, 4).IsRequired();
        builder.Property(profile => profile.CommissionEligible).IsRequired();
        builder.Property(profile => profile.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
    }
}
