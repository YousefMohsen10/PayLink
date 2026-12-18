using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence.Configurations;

public sealed class BillerCallbackLogConfiguration : IEntityTypeConfiguration<BillerCallbackLog>
{
    public void Configure(EntityTypeBuilder<BillerCallbackLog> builder)
    {
        builder.ToTable("BillerCallbackLogs");
        builder.HasKey(log => log.BillerCallbackLogId);
        builder.Property(log => log.BillerCode).HasMaxLength(50).IsRequired();
        builder.Property(log => log.PaymentReference).HasMaxLength(100).IsRequired();
        builder.Property(log => log.ExternalCallbackId).HasMaxLength(150).IsRequired();
        builder.Property(log => log.Outcome).HasMaxLength(32).IsRequired();
        builder.Property(log => log.PayloadHash).HasColumnType("char(64)").HasMaxLength(64).IsRequired();
        builder.Property(log => log.RawPayload).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(log => log.ReceivedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(log => log.PaymentReference);
        builder.HasIndex(log => new { log.BillerCode, log.PaymentReference, log.ExternalCallbackId })
            .IsUnique()
            .HasFilter("[IsDuplicate] = 0");
    }
}
