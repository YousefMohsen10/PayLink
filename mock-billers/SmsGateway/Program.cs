using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var messages = new ConcurrentDictionary<string, RecordedMessage>(StringComparer.Ordinal);
var unavailable = false;
var faultLock = new object();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "SmsGateway" }));

app.MapPost("/messages", (MessageRequest request, HttpContext context) =>
{
    bool isUnavailable;
    lock (faultLock) isUnavailable = unavailable;
    if (isUnavailable)
        return Results.Json(new { code = "SMS_PROVIDER_UNAVAILABLE", message = "The mock messaging provider is unavailable." }, statusCode: 503);

    var channel = request.Channel?.ToLowerInvariant();
    var recipient = request.Recipient ?? request.AccountId?.ToString();
    var correlationId = request.CorrelationId ?? request.NotificationId?.ToString();

    if (string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(request.Message) ||
        channel is not ("sms" or "push") || string.IsNullOrWhiteSpace(correlationId))
        return Results.BadRequest(new { code = "INVALID_MESSAGE", message = "Recipient/account ID, message, correlation ID/notification ID, and a supported channel are required." });

    var messageId = $"SMS-{Guid.NewGuid():N}";
    var recorded = new RecordedMessage(
        messageId,
        recipient,
        channel,
        request.Message,
        correlationId,
        "accepted",
        DateTimeOffset.UtcNow,
        request.Subject,
        request.PaymentId);
    messages[messageId] = recorded;

    context.Response.Headers["X-Provider-Reference"] = messageId;
    return Results.Accepted($"/_admin/messages/{messageId}", new { messageId, status = "accepted" });
});

app.MapGet("/_admin/messages", () => Results.Ok(new { messages = messages.Values.OrderByDescending(m => m.CreatedAt) }));
app.MapGet("/_admin/messages/{messageId}", (string messageId) =>
    messages.TryGetValue(messageId, out var message) ? Results.Ok(message) : Results.NotFound(new { code = "MESSAGE_NOT_FOUND" }));

app.MapPost("/_admin/fault", (SmsFaultRequest request) =>
{
    lock (faultLock) unavailable = request.Unavailable;
    return Results.Ok(new { unavailable });
});
app.MapGet("/_admin/fault", () =>
{
    lock (faultLock) return Results.Ok(new { unavailable });
});

app.Run();

public partial class Program { }
record MessageRequest(
    string? Recipient,
    string? Channel,
    string? Message,
    string? CorrelationId,
    Guid? NotificationId,
    Guid? AccountId,
    Guid? PaymentId,
    string? Subject);
record RecordedMessage(
    string MessageId,
    string Recipient,
    string Channel,
    string Message,
    string CorrelationId,
    string Status,
    DateTimeOffset CreatedAt,
    string? Subject,
    Guid? PaymentId);
record SmsFaultRequest(bool Unavailable);
