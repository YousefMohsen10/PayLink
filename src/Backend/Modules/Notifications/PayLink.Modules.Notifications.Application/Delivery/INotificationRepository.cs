using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Application.Delivery;

public interface INotificationRepository
{
    Task SaveAsync(Notification notification, CancellationToken cancellationToken = default);
}

public interface IIdempotentNotificationRepository : INotificationRepository
{
    Task<bool> TryCreateAsync(Notification notification, CancellationToken cancellationToken = default);
    Task<Notification?> FindByEventAsync(Guid integrationEventId, PayLink.Modules.Notifications.Domain.Enums.NotificationChannel channel, CancellationToken cancellationToken = default);
}
