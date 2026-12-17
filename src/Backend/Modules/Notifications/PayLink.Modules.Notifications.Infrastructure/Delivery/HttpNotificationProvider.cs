using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Domain.Entities;

namespace PayLink.Modules.Notifications.Infrastructure.Delivery;

/// <summary>HTTP adapter for the configured Mock SMS/notification gateway endpoint.</summary>
public sealed class HttpNotificationProvider(HttpClient httpClient, Uri endpoint) : INotificationProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<NotificationProviderResult> SendAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        var request = new NotificationProviderRequest(
            notification.NotificationId,
            notification.AccountId,
            notification.PaymentId,
            notification.Channel,
            notification.Subject,
            notification.Message);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync(endpoint, request, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            return NotificationProviderResult.Failure($"Provider unavailable: {exception.Message}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return NotificationProviderResult.Failure("Provider request timed out.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                return NotificationProviderResult.Failure($"HTTP {(int)response.StatusCode}");
            }

            var reference = response.Headers.TryGetValues("X-Provider-Reference", out var values)
                ? values.FirstOrDefault()
                : null;
            return NotificationProviderResult.Success(reference);
        }
    }
}
