using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(notification => notification.NotificationId);
        builder.Property(notification => notification.AccountId).IsRequired();
        builder.Property(notification => notification.IntegrationEventId);
        builder.Property(notification => notification.NotificationType).HasMaxLength(64).IsRequired();
        builder.Property(notification => notification.Channel).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(notification => notification.Subject).HasMaxLength(256).IsRequired();
        builder.Property(notification => notification.Message).HasMaxLength(2000).IsRequired();
        builder.Property(notification => notification.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(notification => notification.LastError).HasMaxLength(2000);
        builder.Property(notification => notification.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        builder.Property(notification => notification.DeliveredAtUtc).HasColumnType("datetimeoffset");
        builder.HasIndex(notification => notification.PaymentId);
        builder.HasIndex(notification => new { notification.IntegrationEventId, notification.Channel })
            .IsUnique().HasFilter("[IntegrationEventId] IS NOT NULL");
        builder.HasMany(notification => notification.Attempts)
            .WithOne()
            .HasForeignKey(attempt => attempt.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(notification => notification.Attempts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
