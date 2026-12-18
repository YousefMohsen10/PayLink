using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Infrastructure.Persistence;

public sealed class NotificationRepository(NotificationsDbContext dbContext) : IIdempotentNotificationRepository
{
    public Task<Notification?> FindByEventAsync(Guid integrationEventId,
        PayLink.Modules.Notifications.Domain.Enums.NotificationChannel channel,
        CancellationToken cancellationToken = default)
        => dbContext.Notifications.Include(item => item.Attempts)
            .SingleOrDefaultAsync(item => item.IntegrationEventId == integrationEventId && item.Channel == channel, cancellationToken);

    public async Task<bool> TryCreateAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        if (notification.IntegrationEventId is null)
        {
            await dbContext.Notifications.AddAsync(notification, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        if (await dbContext.Notifications.AnyAsync(item => item.IntegrationEventId == notification.IntegrationEventId
                && item.Channel == notification.Channel, cancellationToken)) return false;
        await dbContext.Notifications.AddAsync(notification, cancellationToken);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            dbContext.Entry(notification).State = EntityState.Detached;
            if (await dbContext.Notifications.AnyAsync(item => item.IntegrationEventId == notification.IntegrationEventId
                    && item.Channel == notification.Channel, cancellationToken)) return false;
            throw;
        }
    }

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
