using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Application.Events;
using PayLink.Modules.Notifications.Application.Templates;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;
using Xunit;

namespace PayLink.UnitTests;

public sealed class PaymentNotificationObserverTests
{
    [Fact]
    public async Task Completed_payment_renders_configured_template_for_both_channels()
    {
        var store = new InMemoryNotificationRepository();
        var provider = new CapturingProvider();
        var observer = CreateObserver(provider, store, new NotificationTemplates(
            "Paid {PaymentReference}", "{BillerName}: {BillAmount}/{ServiceFee}/{TotalAmount} at {Timestamp}",
            "Failed {PaymentReference}", "{Reason}; {FundsStatus}"));

        await observer.HandleAsync(CompletedEvent());

        Assert.Equal(2, store.Items.Count);
        Assert.Contains(store.Items, notification => notification.Channel == NotificationChannel.Sms);
        Assert.Contains(store.Items, notification => notification.Channel == NotificationChannel.Push);
        Assert.All(store.Items, notification => Assert.Contains("PAY-42", notification.Subject));
        Assert.All(store.Items, notification => Assert.Contains("Electricity", notification.Message));
        Assert.All(store.Items, notification => Assert.Contains("105.00", notification.Message));
    }

    [Fact]
    public async Task Failed_refunded_payment_template_includes_refusal_and_funds_release()
    {
        var store = new InMemoryNotificationRepository();
        var provider = new CapturingProvider();
        var observer = CreateObserver(provider, store, NotificationTemplates.Default);

        await observer.HandleAsync(CompletedEvent(PaymentNotificationEventType.FailedRefunded, "ACCOUNT_BLOCKED"));

        Assert.All(store.Items, notification =>
        {
            Assert.Contains("ACCOUNT_BLOCKED", notification.Message);
            Assert.Contains("released", notification.Message, StringComparison.OrdinalIgnoreCase);
        });
    }

    private static PaymentNotificationObserver CreateObserver(
        CapturingProvider provider,
        InMemoryNotificationRepository store,
        NotificationTemplates templates)
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero));
        var dispatcher = new NotificationDeliveryDispatcher(provider, clock, store);
        return new PaymentNotificationObserver(dispatcher, new NotificationTemplateRenderer(templates), clock);
    }

    private static PaymentNotificationEvent CompletedEvent(
        PaymentNotificationEventType type = PaymentNotificationEventType.Completed,
        string? reason = null) => new(
        Guid.NewGuid(), new DateTimeOffset(2026, 12, 17, 11, 59, 0, TimeSpan.Zero),
        Guid.NewGuid(), Guid.NewGuid(), "PAY-42", "Electricity", 100m, 5m, 105m, type, reason);

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class CapturingProvider : INotificationProvider
    {
        public Task<NotificationProviderResult> SendAsync(
            Notification notification,
            CancellationToken cancellationToken = default) => Task.FromResult(NotificationProviderResult.Success());
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        public List<Notification> Items { get; } = [];

        public Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            if (!Items.Contains(notification)) Items.Add(notification);
            return Task.CompletedTask;
        }
    }
}
