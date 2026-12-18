using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Infrastructure.Events;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Application.Events;
using PayLink.Modules.Notifications.Infrastructure.Delivery;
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

    [Fact]
    public void Module_registration_resolves_event_publisher_and_provider_without_opening_database()
    {
        var services = new ServiceCollection();
        services.AddNotificationsModule(
            "Server=localhost;Database=PayLink;User Id=sa;Password=not-used;TrustServerCertificate=True",
            new Uri("http://mock-sms/api/notifications"));
        using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();

        var publisher = scope.ServiceProvider.GetRequiredService<IIntegrationEventPublisher>();
        var provider = scope.ServiceProvider.GetRequiredService<INotificationProvider>();
        var observer = Assert.Single(scope.ServiceProvider.GetServices<IIntegrationEventHandler>());

        Assert.IsType<InProcessIntegrationEventPublisher>(publisher);
        Assert.IsType<HttpNotificationProvider>(provider);
        Assert.IsType<PaymentNotificationObserver>(observer);
    }
}
