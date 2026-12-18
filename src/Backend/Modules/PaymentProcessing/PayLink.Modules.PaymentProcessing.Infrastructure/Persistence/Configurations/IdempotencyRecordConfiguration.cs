using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.PaymentProcessing.Domain.Entities;

namespace PayLink.Modules.PaymentProcessing.Infrastructure.Persistence.Configurations;

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords");
        builder.HasKey(r => r.IdempotencyRecordId);
        builder.Property(r => r.AccountId).IsRequired();
        builder.Property(r => r.IdempotencyKey).HasMaxLength(200).IsRequired();
        builder.HasIndex(r => new { r.AccountId, r.IdempotencyKey }).IsUnique();
        builder.Property(r => r.Operation).HasMaxLength(100).IsRequired();
        builder.Property(r => r.RequestHash).HasColumnType("char(64)").HasMaxLength(64).IsRequired();
        builder.Property(r => r.CreatedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(r => r.ExpiresAtUtc).HasColumnType("datetime2").IsRequired();
    }
}
