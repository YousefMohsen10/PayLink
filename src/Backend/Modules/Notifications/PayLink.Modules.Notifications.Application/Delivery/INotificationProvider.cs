using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Application.Delivery;

public interface INotificationProvider
{
    Task<NotificationProviderResult> SendAsync(
        Notification notification,
        CancellationToken cancellationToken = default);
}

public sealed record NotificationProviderResult(
    bool Succeeded,
    string? ProviderReference = null,
    string? ErrorMessage = null)
{
    public static NotificationProviderResult Success(string? providerReference = null) =>
        new(true, providerReference);

    public static NotificationProviderResult Failure(string errorMessage) =>
        new(false, ErrorMessage: errorMessage);
}
