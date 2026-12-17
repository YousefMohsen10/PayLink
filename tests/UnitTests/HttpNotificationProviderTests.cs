using System.Net;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;
using PayLink.Modules.Notifications.Infrastructure.Delivery;
using Xunit;

namespace PayLink.UnitTests;

public sealed class HttpNotificationProviderTests
{
    [Fact]
    public async Task Http_503_is_reported_as_a_retryable_provider_failure()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = new HttpClient(handler);
        var provider = new HttpNotificationProvider(client, new Uri("http://sms-gateway/api/notifications"));

        var result = await provider.SendAsync(CreateNotification());

        Assert.False(result.Succeeded);
        Assert.Equal("HTTP 503", result.ErrorMessage);
        Assert.Equal("http://sms-gateway/api/notifications", handler.RequestUri);
        Assert.Contains("\"channel\":\"Sms\"", handler.RequestContent);
        Assert.Contains("\"message\":\"Payment complete\"", handler.RequestContent);
    }

    [Fact]
    public async Task Successful_http_response_returns_provider_reference()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.Accepted);
            response.Headers.Add("X-Provider-Reference", "sms-99");
            return response;
        });
        using var client = new HttpClient(handler);
        var provider = new HttpNotificationProvider(client, new Uri("http://sms-gateway/api/notifications"));

        var result = await provider.SendAsync(CreateNotification());

        Assert.True(result.Succeeded);
        Assert.Equal("sms-99", result.ProviderReference);
    }

    private static Notification CreateNotification() => new(
        Guid.NewGuid(), Guid.NewGuid(), "PaymentCompleted", NotificationChannel.Sms,
        "Paid", "Payment complete", DateTimeOffset.UtcNow);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public string? RequestUri { get; private set; }
        public string? RequestContent { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri?.ToString();
            RequestContent = await request.Content!.ReadAsStringAsync(cancellationToken);
            return responseFactory(request);
        }
    }
}
