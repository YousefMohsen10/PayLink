using PayLink.Modules.Notifications.Domain.Enums;

namespace PayLink.Modules.Notifications.Domain.Entities;

public sealed class NotificationAttempt
{
    public NotificationAttempt(
        Guid notificationId,
        int attemptNumber,
        NotificationStatus status,
        DateTimeOffset attemptedAtUtc,
        string? providerReference = null,
        string? errorMessage = null)
    {
        NotificationId = notificationId;
        AttemptNumber = attemptNumber;
        Status = status;
        AttemptedAtUtc = attemptedAtUtc;
        ProviderReference = providerReference;
        ErrorMessage = errorMessage;
    }

    private NotificationAttempt() { }

    public Guid NotificationAttemptId { get; } = Guid.NewGuid();
    public Guid NotificationId { get; private set; }
    public int AttemptNumber { get; }
    public NotificationStatus Status { get; }
    public string? ProviderReference { get; }
    public string? ErrorMessage { get; }
    public DateTimeOffset AttemptedAtUtc { get; }
}
