using PayLink.Modules.Notifications.Domain.Enums;

namespace PayLink.Modules.Notifications.Domain.Entities;

public sealed class Notification
{
    private readonly List<NotificationAttempt> _attempts = [];

    private Notification() { }

    public Notification(
        Guid accountId,
        Guid? paymentId,
        string notificationType,
        NotificationChannel channel,
        string subject,
        string message,
        DateTimeOffset createdAtUtc,
        Guid? integrationEventId = null)
    {
        NotificationId = Guid.NewGuid();
        AccountId = accountId;
        PaymentId = paymentId;
        NotificationType = notificationType;
        Channel = channel;
        Subject = subject;
        Message = message;
        CreatedAtUtc = createdAtUtc;
        IntegrationEventId = integrationEventId;
    }

    public Guid NotificationId { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public Guid? IntegrationEventId { get; private set; }
    public string NotificationType { get; private set; } = string.Empty;
    public NotificationChannel Channel { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }
    public IReadOnlyList<NotificationAttempt> Attempts => _attempts;

    public void RecordAttempt(
        int attemptNumber,
        bool succeeded,
        DateTimeOffset attemptedAtUtc,
        string? providerReference = null,
        string? errorMessage = null,
        int maxRetries = 3)
    {
        if (maxRetries < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRetries));
        }

        if (Status is NotificationStatus.Delivered or NotificationStatus.Undelivered)
        {
            throw new InvalidOperationException("A terminal notification cannot be attempted again.");
        }

        if (attemptNumber != Attempts.Count + 1)
        {
            throw new InvalidOperationException("Notification attempts must be recorded in order.");
        }

        if (succeeded)
        {
            RetryCount = attemptNumber - 1;
            Status = NotificationStatus.Delivered;
            DeliveredAtUtc = attemptedAtUtc;
            LastError = null;
            _attempts.Add(new NotificationAttempt(NotificationId, attemptNumber, Status, attemptedAtUtc, providerReference));
            return;
        }

        LastError = errorMessage ?? "Notification provider failed without an error message.";
        if (attemptNumber == 1)
        {
            Status = NotificationStatus.Retrying;
        }
        else
        {
            RetryCount++;
            Status = RetryCount >= maxRetries ? NotificationStatus.Undelivered : NotificationStatus.Retrying;
        }

        _attempts.Add(new NotificationAttempt(NotificationId, attemptNumber, Status, attemptedAtUtc, errorMessage: LastError));
    }
}
