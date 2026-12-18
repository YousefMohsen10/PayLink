using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.AuditLogId);

        builder.Property(x => x.ActorAccountId);
        builder.Property(x => x.ActorRole).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityReference).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Amount).HasColumnType("decimal(18,2)");
        builder.Property(x => x.OldValues).HasColumnType("nvarchar(max)");
        builder.Property(x => x.NewValues).HasColumnType("nvarchar(max)");
        builder.Property(x => x.IpAddress).HasMaxLength(45);
        builder.Property(x => x.OccurredAtUtc)
            .HasColumnName("OccurredAt")
            .HasColumnType("datetime2")
            .IsRequired();

        builder.HasIndex(x => x.OccurredAtUtc).HasDatabaseName("IX_AuditLogs_OccurredAt");
        builder.HasIndex(x => new { x.EntityType, x.EntityReference }).HasDatabaseName("IX_AuditLogs_Entity");
        builder.HasIndex(x => x.ActorAccountId).HasDatabaseName("IX_AuditLogs_ActorAccountId");
    }
}
