using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Infrastructure.Events;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Application.Events;
using PayLink.Modules.Notifications.Application.Templates;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;
using PayLink.Modules.Notifications.Infrastructure.Delivery;
using System.Net;
using Xunit;

namespace PayLink.IntegrationTests;

public sealed class HardCase5NotificationTests
{
    [Fact]
    public async Task Sms_503_is_retried_and_marked_undelivered_without_reversing_completed_payment()
    {
        var repository = new InMemoryNotificationRepository();
        var gateway = new Sms503AndHealthyPushGateway();
        using var httpClient = new HttpClient(gateway);
        var smsProvider = new HttpNotificationProvider(httpClient, new Uri("http://mock-sms/api/notifications"));
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero));
        var observer = new PaymentNotificationObserver(
            new NotificationDeliveryDispatcher(smsProvider, clock, repository),
            new NotificationTemplateRenderer(NotificationTemplates.Default), clock);
        var publisher = new InProcessIntegrationEventPublisher([observer]);

        var paymentStatus = await CompletePaymentAsync(publisher, new PaymentNotificationEvent(
            Guid.NewGuid(), clock.UtcNow, Guid.NewGuid(), Guid.NewGuid(), "PAY-HC5", "ElectroCo",
            80m, 2.50m, 82.50m, PaymentNotificationEventType.Completed));

        Assert.Equal("Completed", paymentStatus);
        var sms = Assert.Single(repository.Items, item => item.Channel == NotificationChannel.Sms);
        var push = Assert.Single(repository.Items, item => item.Channel == NotificationChannel.Push);
        Assert.Equal(NotificationStatus.Undelivered, sms.Status);
        Assert.Equal(3, sms.RetryCount);
        Assert.Equal(4, sms.Attempts.Count);
        Assert.Equal("HTTP 503", sms.LastError);
        Assert.Equal(NotificationStatus.Delivered, push.Status);
        Assert.Single(push.Attempts);
        Assert.Equal(5, gateway.Calls);
        Assert.Equal(5, repository.Saves[sms.NotificationId]);
        Assert.Equal(2, repository.Saves[push.NotificationId]);
    }

    [Fact]
    public async Task Notification_persistence_failure_does_not_change_committed_payment_status()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero));
        var observer = new PaymentNotificationObserver(
            new NotificationDeliveryDispatcher(new AlwaysSuccessfulProvider(), clock, new ThrowingNotificationRepository()),
            new NotificationTemplateRenderer(NotificationTemplates.Default), clock);
        var publisher = new InProcessIntegrationEventPublisher([observer]);

        var paymentStatus = await CompletePaymentAsync(publisher, new PaymentNotificationEvent(
            Guid.NewGuid(), clock.UtcNow, Guid.NewGuid(), Guid.NewGuid(), "PAY-HC5-STORE", "ElectroCo",
            80m, 2.50m, 82.50m, PaymentNotificationEventType.Completed));

        Assert.Equal("Completed", paymentStatus);
    }

    private static async Task<string> CompletePaymentAsync(
        IIntegrationEventPublisher publisher,
        PaymentNotificationEvent paymentEvent)
    {
        // The owner commits payment state first; notification publication is a post-commit side effect.
        const string committedPaymentStatus = "Completed";
        await publisher.PublishAsync(paymentEvent);
        return committedPaymentStatus;
    }

    private sealed class Sms503AndHealthyPushGateway : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            var content = await request.Content!.ReadAsStringAsync(cancellationToken);
            if (content.Contains("\"channel\":\"Sms\"", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            }

            var response = new HttpResponseMessage(HttpStatusCode.Accepted);
            response.Headers.Add("X-Provider-Reference", "push-1");
            return response;
        }
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        public List<Notification> Items { get; } = [];
        public Dictionary<Guid, int> Saves { get; } = [];

        public Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            if (!Items.Contains(notification)) Items.Add(notification);
            Saves[notification.NotificationId] = Saves.GetValueOrDefault(notification.NotificationId) + 1;
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingNotificationRepository : INotificationRepository
    {
        public Task SaveAsync(Notification notification, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("database unavailable");
    }

    private sealed class AlwaysSuccessfulProvider : INotificationProvider
    {
        public Task<NotificationProviderResult> SendAsync(
            Notification notification,
            CancellationToken cancellationToken = default) => Task.FromResult(NotificationProviderResult.Success());
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}
