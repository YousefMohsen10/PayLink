using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Infrastructure.Persistence.Configurations;

public sealed class NotificationAttemptConfiguration : IEntityTypeConfiguration<NotificationAttempt>
{
    public void Configure(EntityTypeBuilder<NotificationAttempt> builder)
    {
        builder.ToTable("NotificationAttempts");
        builder.HasKey(attempt => attempt.NotificationAttemptId);
        builder.HasIndex(attempt => new { attempt.NotificationId, attempt.AttemptNumber }).IsUnique();
        builder.Property(attempt => attempt.AttemptNumber).IsRequired();
        builder.Property(attempt => attempt.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(attempt => attempt.ProviderReference).HasMaxLength(256);
        builder.Property(attempt => attempt.ErrorMessage).HasMaxLength(2000);
        builder.Property(attempt => attempt.AttemptedAtUtc).HasColumnType("datetimeoffset").IsRequired();
    }
}
