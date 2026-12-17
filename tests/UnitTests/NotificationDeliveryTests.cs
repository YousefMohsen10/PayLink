using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;
using Xunit;

namespace PayLink.UnitTests;

public sealed class NotificationDeliveryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Delivery_failure_is_recorded_and_marked_undelivered_after_three_retries()
    {
        var provider = new FakeNotificationProvider(_ => NotificationProviderResult.Failure("HTTP 503"));
        var notification = CreateNotification();
        var repository = new InMemoryNotificationRepository();
        var dispatcher = new NotificationDeliveryDispatcher(provider, new FixedDateTimeProvider(Now), repository);

        await dispatcher.DeliverAsync(notification);

        Assert.Equal(NotificationStatus.Undelivered, notification.Status);
        Assert.Equal(3, notification.RetryCount);
        Assert.Equal(4, provider.Attempts.Count);
        Assert.Equal(4, notification.Attempts.Count);
        Assert.All(notification.Attempts, attempt => Assert.Equal("HTTP 503", attempt.ErrorMessage));
        Assert.Equal(5, repository.SaveCount);
    }

    [Fact]
    public async Task Delivery_stops_when_a_retry_succeeds_and_records_success()
    {
        var provider = new FakeNotificationProvider(attempt => attempt == 1
            ? NotificationProviderResult.Failure("HTTP 503")
            : NotificationProviderResult.Success("sms-42"));
        var notification = CreateNotification();
        var repository = new InMemoryNotificationRepository();
        var dispatcher = new NotificationDeliveryDispatcher(provider, new FixedDateTimeProvider(Now), repository);

        await dispatcher.DeliverAsync(notification);

        Assert.Equal(NotificationStatus.Delivered, notification.Status);
        Assert.Equal(1, notification.RetryCount);
        Assert.Equal(2, provider.Attempts.Count);
        Assert.Equal("sms-42", notification.Attempts[^1].ProviderReference);
        Assert.NotNull(notification.DeliveredAtUtc);
        Assert.Equal(3, repository.SaveCount);
    }

    [Fact]
    public async Task Provider_exception_is_recorded_as_a_failed_attempt()
    {
        var provider = new ThrowingNotificationProvider();
        var notification = CreateNotification();
        var dispatcher = new NotificationDeliveryDispatcher(provider, new FixedDateTimeProvider(Now), new InMemoryNotificationRepository());

        await dispatcher.DeliverAsync(notification);

        Assert.Equal(NotificationStatus.Undelivered, notification.Status);
        Assert.Equal(4, notification.Attempts.Count);
        Assert.Equal("gateway unavailable", notification.LastError);
    }

    [Fact]
    public void Terminal_notification_cannot_record_an_additional_attempt()
    {
        var notification = CreateNotification();
        notification.RecordAttempt(1, true, Now, "provider-1");

        Assert.Throws<InvalidOperationException>(() =>
            notification.RecordAttempt(2, false, Now.AddSeconds(1), errorMessage: "late failure"));
    }

    private static Notification CreateNotification() => new(
        Guid.NewGuid(), Guid.NewGuid(), "PaymentCompleted", NotificationChannel.Sms,
        "Payment complete", "Your payment completed.", Now);

    private sealed class FixedDateTimeProvider(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class FakeNotificationProvider(
        Func<int, NotificationProviderResult> resultForAttempt) : INotificationProvider
    {
        public List<int> Attempts { get; } = [];

        public Task<NotificationProviderResult> SendAsync(
            Notification notification,
            CancellationToken cancellationToken = default)
        {
            var attemptNumber = Attempts.Count + 1;
            Attempts.Add(attemptNumber);
            return Task.FromResult(resultForAttempt(attemptNumber));
        }
    }

    private sealed class ThrowingNotificationProvider : INotificationProvider
    {
        public Task<NotificationProviderResult> SendAsync(
            Notification notification,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("gateway unavailable");
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        public int SaveCount { get; private set; }

        public Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
