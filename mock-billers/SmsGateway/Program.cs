using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var messages = new ConcurrentDictionary<string, RecordedMessage>(StringComparer.Ordinal);
var unavailable = false;
var faultLock = new object();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "SmsGateway" }));

app.MapPost("/messages", (MessageRequest request) =>
{
    bool isUnavailable;
    lock (faultLock) isUnavailable = unavailable;
    if (isUnavailable)
        return Results.Json(new { code = "SMS_PROVIDER_UNAVAILABLE", message = "The mock messaging provider is unavailable." }, statusCode: 503);
    if (string.IsNullOrWhiteSpace(request.Recipient) || string.IsNullOrWhiteSpace(request.Message) ||
        request.Channel is not ("sms" or "push") || string.IsNullOrWhiteSpace(request.CorrelationId))
        return Results.BadRequest(new { code = "INVALID_MESSAGE", message = "Recipient, message, correlation ID, and a supported channel are required." });

    var messageId = $"SMS-{Guid.NewGuid():N}";
    var recorded = new RecordedMessage(messageId, request.Recipient, request.Channel, request.Message, request.CorrelationId, "accepted", DateTimeOffset.UtcNow);
    messages[messageId] = recorded;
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
record MessageRequest(string Recipient, string Channel, string Message, string CorrelationId);
record RecordedMessage(string MessageId, string Recipient, string Channel, string Message, string CorrelationId, string Status, DateTimeOffset CreatedAt);
record SmsFaultRequest(bool Unavailable);
