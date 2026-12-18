using PayLink.Modules.Notifications.Domain.Enums;

namespace PayLink.Modules.Notifications.Infrastructure.Delivery;

/// <summary>JSON contract sent to the configured notification gateway.</summary>
public sealed record NotificationProviderRequest(
    Guid NotificationId,
    Guid AccountId,
    Guid? PaymentId,
    NotificationChannel Channel,
    string Subject,
    string Message);
