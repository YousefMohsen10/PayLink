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
        if (repository is IIdempotentNotificationRepository idempotentRepository)
        {
            if (!await idempotentRepository.TryCreateAsync(notification, cancellationToken))
            {
                if (notification.IntegrationEventId is not { } eventId) return;
                notification = await idempotentRepository.FindByEventAsync(eventId, notification.Channel, cancellationToken)
                    ?? throw new InvalidOperationException("An idempotent notification could not be reloaded.");
                if (notification.Status is NotificationStatus.Delivered or NotificationStatus.Undelivered) return;
            }
        }
        else
        {
            await repository.SaveAsync(notification, cancellationToken);
        }

        for (var attemptNumber = notification.Attempts.Count + 1; attemptNumber <= MaxRetries + 1; attemptNumber++)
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
