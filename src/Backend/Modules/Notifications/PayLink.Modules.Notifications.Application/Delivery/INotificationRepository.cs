using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Application.Delivery;

public interface INotificationRepository
{
    Task SaveAsync(Notification notification, CancellationToken cancellationToken = default);
}
