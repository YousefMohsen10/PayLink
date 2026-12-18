using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;

namespace PayLink.Modules.Notifications.Application.Delivery;

/// <summary>Attempts delivery once and then retries at most three times.</summary>
public sealed class NotificationDeliveryDispatcher(
    INotificationProvider provider,
    IDateTimeProvider dateTimeProvider,
    INotificationRepository repository)
{
    public const int MaxRetries = 3;

    public async Task DeliverAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        await repository.SaveAsync(notification, cancellationToken);

        for (var attemptNumber = 1; attemptNumber <= MaxRetries + 1; attemptNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            NotificationProviderResult result;
            try
            {
                result = await provider.SendAsync(notification, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                result = NotificationProviderResult.Failure(exception.Message);
            }

            notification.RecordAttempt(
                attemptNumber,
                result.Succeeded,
                dateTimeProvider.UtcNow,
                result.ProviderReference,
                result.ErrorMessage,
                MaxRetries);
            await repository.SaveAsync(notification, cancellationToken);

            if (notification.Status is NotificationStatus.Delivered or NotificationStatus.Undelivered)
            {
                return;
            }
        }
    }
}
