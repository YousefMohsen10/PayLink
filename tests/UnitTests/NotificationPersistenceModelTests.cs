using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Notifications.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class NotificationPersistenceModelTests
{
    [Fact]
    public void Model_maps_notifications_and_attempts_to_separate_linked_tables()
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlServer("Server=localhost;Database=PayLink;User Id=sa;Password=not-used;TrustServerCertificate=True")
            .Options;
        using var context = new NotificationsDbContext(options);

        var notification = context.Model.FindEntityType("PayLink.Modules.Notifications.Domain.Entities.Notification");
        var attempt = context.Model.FindEntityType("PayLink.Modules.Notifications.Domain.Entities.NotificationAttempt");

        Assert.NotNull(notification);
        Assert.NotNull(attempt);
        Assert.Equal("Notifications", notification.GetTableName());
        Assert.Equal("NotificationAttempts", attempt.GetTableName());
        Assert.Contains(attempt.GetForeignKeys(), foreignKey => foreignKey.PrincipalEntityType == notification);
        Assert.Contains(attempt.GetIndexes(), index => index.IsUnique && index.Properties.Count == 2);
        Assert.Contains(context.Database.GetMigrations(), migration => migration == "20261217120000_InitialNotifications");
    }
}
