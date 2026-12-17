using PayLink.Modules.Notifications.Domain.Enums;

namespace PayLink.Modules.Notifications.Domain.Entities;

public sealed class NotificationAttempt
{
    public NotificationAttempt(
        int attemptNumber,
        NotificationStatus status,
        DateTimeOffset attemptedAtUtc,
        string? providerReference = null,
        string? errorMessage = null)
    {
        AttemptNumber = attemptNumber;
        Status = status;
        AttemptedAtUtc = attemptedAtUtc;
        ProviderReference = providerReference;
        ErrorMessage = errorMessage;
    }

    public Guid NotificationAttemptId { get; } = Guid.NewGuid();
    public int AttemptNumber { get; }
    public NotificationStatus Status { get; }
    public string? ProviderReference { get; }
    public string? ErrorMessage { get; }
    public DateTimeOffset AttemptedAtUtc { get; }
}
