using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Application.Templates;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;

namespace PayLink.Modules.Notifications.Application.Events;

/// <summary>Observes committed payment facts and creates independent SMS and Push notifications.</summary>
public sealed class PaymentNotificationObserver(
    NotificationDeliveryDispatcher dispatcher,
    NotificationTemplateRenderer templateRenderer,
    IDateTimeProvider dateTimeProvider) : IIntegrationEventHandler
{
    public bool CanHandle(IIntegrationEvent integrationEvent) => integrationEvent is PaymentNotificationEvent;

    public async Task HandleAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        if (integrationEvent is not PaymentNotificationEvent paymentEvent)
        {
            throw new ArgumentException("Unsupported integration event.", nameof(integrationEvent));
        }

        var (subject, message) = templateRenderer.Render(paymentEvent);
        foreach (var channel in new[] { NotificationChannel.Sms, NotificationChannel.Push })
        {
            var notification = new Notification(
                paymentEvent.AccountId,
                paymentEvent.PaymentId,
                paymentEvent.EventType.ToString(),
                channel,
                subject,
                message,
                dateTimeProvider.UtcNow,
                paymentEvent.EventId);

            // Each channel has its own delivery state. A failed SMS never prevents Push.
            await dispatcher.DeliverAsync(notification, cancellationToken);
        }
    }
}
