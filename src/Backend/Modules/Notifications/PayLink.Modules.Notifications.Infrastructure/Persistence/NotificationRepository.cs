using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Infrastructure.Persistence;

public sealed class NotificationRepository(NotificationsDbContext dbContext) : INotificationRepository
{
    public async Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        var entry = dbContext.Entry(notification);
        if (entry.State == EntityState.Detached)
        {
            if (await dbContext.Notifications.AnyAsync(
                    item => item.NotificationId == notification.NotificationId,
                    cancellationToken))
            {
                dbContext.Notifications.Update(notification);
            }
            else
            {
                await dbContext.Notifications.AddAsync(notification, cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
