using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient();
var app = builder.Build();
var payments = new ConcurrentDictionary<string, TopUpPayment>(StringComparer.Ordinal);
var callbackSecret = Environment.GetEnvironmentVariable("TOPUPNET_CALLBACK_SECRET") ?? "local-topupnet-secret";
var processingDelay = int.TryParse(Environment.GetEnvironmentVariable("TOPUPNET_PROCESSING_DELAY_SECONDS"), out var configuredDelay) ? Math.Clamp(configuredDelay, 1, 60) : 5;
var callbackMaxAttempts = int.TryParse(Environment.GetEnvironmentVariable("TOPUPNET_CALLBACK_MAX_ATTEMPTS"), out var configuredAttempts) ? Math.Clamp(configuredAttempts, 1, 10) : 3;
var callbackRetryDelayMs = int.TryParse(Environment.GetEnvironmentVariable("TOPUPNET_CALLBACK_RETRY_DELAY_MS"), out var configuredRetryDelay) ? Math.Clamp(configuredRetryDelay, 50, 10000) : 250;
var duplicateSuccessCallbacks = false;
var callbackOutcome = "success";
var faultLock = new object();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "TopUpNet" }));

app.MapPost("/topup", (TopUpRequest request, IHttpClientFactory clients) =>
{
    if (string.IsNullOrWhiteSpace(request.PaymentReference) || string.IsNullOrWhiteSpace(request.MobileNumber) ||
        string.IsNullOrWhiteSpace(request.CallbackUrl) || request.Amount <= 0 || request.Currency != "EGP")
        return Results.BadRequest(new { code = "INVALID_REQUEST", message = "A valid payment reference, mobile number, amount, EGP currency, and callback URL are required." });
    if (!Uri.TryCreate(request.CallbackUrl, UriKind.Absolute, out var callbackUri) || callbackUri.Scheme is not ("http" or "https"))
        return Results.BadRequest(new { code = "INVALID_CALLBACK_URL", message = "The callback URL must be an absolute HTTP or HTTPS URL." });

    var created = new TopUpPayment(request.PaymentReference, request.MobileNumber, request.Amount, request.Currency, request.CallbackUrl, "accepted", null, DateTimeOffset.UtcNow);
    var payment = payments.GetOrAdd(request.PaymentReference, created);
    if (payment.MobileNumber != request.MobileNumber || payment.Amount != request.Amount || payment.CallbackUrl != request.CallbackUrl)
        return Results.Conflict(new { code = "PAYMENT_REFERENCE_CONFLICT", message = "The payment reference was already used with a different request." });

    if (ReferenceEquals(payment, created))
        _ = ProcessCallbackAsync(payment, clients, processingDelay, callbackSecret, callbackMaxAttempts, callbackRetryDelayMs,
            () => { lock (faultLock) return (duplicateSuccessCallbacks, callbackOutcome); });
    return Results.Accepted($"/topup/{Uri.EscapeDataString(request.PaymentReference)}", new { paymentReference = request.PaymentReference, status = "accepted" });
});

app.MapGet("/topup/{paymentReference}", (string paymentReference) =>
    payments.TryGetValue(paymentReference, out var payment)
        ? Results.Ok(new { payment.PaymentReference, payment.Status, payment.ProviderReference, payment.ProcessedAt })
        : Results.NotFound(new { code = "PAYMENT_NOT_FOUND", message = "The payment reference was not found." }));

app.MapPost("/_admin/fault", (TopUpFaultRequest request) =>
{
    if (request.CallbackOutcome is not ("success" or "failed"))
        return Results.BadRequest(new { code = "INVALID_CALLBACK_OUTCOME", message = "Callback outcome must be success or failed." });
    lock (faultLock) { duplicateSuccessCallbacks = request.DuplicateSuccessCallbacks; callbackOutcome = request.CallbackOutcome; }
    return Results.Ok(new { duplicateSuccessCallbacks = duplicateSuccessCallbacks, callbackOutcome });
});
app.MapGet("/_admin/fault", () =>
{
    lock (faultLock) return Results.Ok(new { duplicateSuccessCallbacks, callbackOutcome });
});

app.Run();

async Task ProcessCallbackAsync(
    TopUpPayment payment,
    IHttpClientFactory clients,
    int delaySeconds,
    string secret,
    int maxAttempts,
    int retryDelayMs,
    Func<(bool Duplicate, string Outcome)> getFault)
{
    await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
    var fault = getFault();
    var payload = new TopUpCallback(payment.PaymentReference, $"TOP-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", fault.Outcome,
        fault.Outcome == "failed" ? "TOPUP_REJECTED" : null, DateTimeOffset.UtcNow);
    var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
    var deliveryCount = fault.Duplicate && payload.Status == "success" ? 2 : 1;

    for (var delivery = 0; delivery < deliveryCount; delivery++)
    {
        var delivered = false;
        for (var attempt = 1; attempt <= maxAttempts && !delivered; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, payment.CallbackUrl);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                request.Headers.Add("X-TopUpNet-Signature", signature);
                using var response = await clients.CreateClient().SendAsync(request);
                delivered = response.IsSuccessStatusCode;
                if (!delivered)
                    app.Logger.LogWarning("TopUpNet callback delivery {Delivery} for {PaymentReference} failed with HTTP {StatusCode} on attempt {Attempt}/{MaxAttempts}.",
                        delivery + 1, payment.PaymentReference, (int)response.StatusCode, attempt, maxAttempts);
            }
            catch (Exception exception)
            {
                app.Logger.LogWarning(exception, "TopUpNet callback delivery {Delivery} for {PaymentReference} failed on attempt {Attempt}/{MaxAttempts}.",
                    delivery + 1, payment.PaymentReference, attempt, maxAttempts);
            }

            if (!delivered && attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromMilliseconds(retryDelayMs * Math.Pow(2, attempt - 1)));
        }

        if (delivered)
        {
            payments[payment.PaymentReference] = payment with
            {
                Status = payload.Status,
                ProviderReference = payload.ProviderReference,
                ProcessedAt = payload.ProcessedAt
            };
        }
        else
        {
            app.Logger.LogError("TopUpNet callback delivery {Delivery} for {PaymentReference} exhausted {MaxAttempts} attempts. Payment remains accepted for reconciliation.",
                delivery + 1, payment.PaymentReference, maxAttempts);
        }
    }
}

public partial class Program { }
record TopUpRequest(string PaymentReference, string MobileNumber, decimal Amount, string Currency, string CallbackUrl);
record TopUpPayment(string PaymentReference, string MobileNumber, decimal Amount, string Currency, string CallbackUrl, string Status, string? ProviderReference, DateTimeOffset CreatedAt, DateTimeOffset? ProcessedAt = null);
record TopUpCallback(string PaymentReference, string ProviderReference, string Status, string? FailureCode, DateTimeOffset ProcessedAt);
record TopUpFaultRequest(bool DuplicateSuccessCallbacks, string CallbackOutcome = "success");
