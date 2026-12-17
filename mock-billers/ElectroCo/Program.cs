using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var bills = new ConcurrentDictionary<string, Bill>(StringComparer.OrdinalIgnoreCase)
{
    ["MTR-100045"] = new("MTR-100045", "Sample Customer", "ECO-BILL-2026-0001", 250.00m, "EGP", "2026-12-25", "unpaid"),
    ["MTR-100046"] = new("MTR-100046", "Another Customer", "ECO-BILL-2026-0002", 350.00m, "EGP", "2026-12-28", "unpaid")
};
var payments = new ConcurrentDictionary<string, Payment>(StringComparer.Ordinal);
var paymentLock = new object();
var faultLock = new object();
var faultMode = "none";
var delaySeconds = 0;
var faultOperation = "all";

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "ElectroCo" }));

app.MapGet("/v1/bills/{meterNumber}", async (string meterNumber, CancellationToken cancellationToken) =>
{
    await ApplyFaultAsync("inquiry", cancellationToken);
    if (!bills.TryGetValue(meterNumber, out var bill))
        return Results.NotFound(new ErrorResponse("METER_NOT_FOUND", "The meter number was not found."));
    return Results.Ok(bill);
});

app.MapPost("/v1/payments", async (PaymentRequest request, CancellationToken cancellationToken) =>
{
    await ApplyFaultAsync("payment", cancellationToken);
    if (string.IsNullOrWhiteSpace(request.PaymentReference) || string.IsNullOrWhiteSpace(request.MeterNumber))
        return Results.BadRequest(new ErrorResponse("INVALID_REQUEST", "Payment reference and meter number are required."));
    lock (paymentLock)
    {
        if (payments.TryGetValue(request.PaymentReference, out var existing))
            return Results.Ok(existing);

        if (!bills.TryGetValue(request.MeterNumber, out var bill))
            return Results.NotFound(new ErrorResponse("METER_NOT_FOUND", "The meter number was not found."));
        if (!string.Equals(request.BillReference, bill.BillReference, StringComparison.Ordinal))
            return Results.UnprocessableEntity(new ErrorResponse("BILL_REFERENCE_MISMATCH", "The bill reference does not match."));
        if (!string.Equals(request.Currency, bill.Currency, StringComparison.OrdinalIgnoreCase) || request.Amount != bill.Amount)
            return Results.UnprocessableEntity(new ErrorResponse("AMOUNT_MISMATCH", "The payment amount or currency does not match the bill."));
        if (bill.Status == "paid")
            return Results.UnprocessableEntity(new ErrorResponse("BILL_ALREADY_PAID", "The bill has already been paid."));

        var payment = new Payment(request.PaymentReference, $"ECO-PAY-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", "completed", "Payment completed.", bill.Amount, bill.MeterNumber, DateTimeOffset.UtcNow);
        var saved = payments.GetOrAdd(request.PaymentReference, payment);
        bills[request.MeterNumber] = bill with { Status = "paid" };
        return Results.Ok(saved);
    }
});

app.MapGet("/v1/payments/{paymentReference}", async (string paymentReference, CancellationToken cancellationToken) =>
{
    await ApplyFaultAsync("status", cancellationToken);
    return payments.TryGetValue(paymentReference, out var payment)
        ? Results.Ok(new { payment.PaymentReference, payment.BillerReference, payment.Status })
        : Results.NotFound(new ErrorResponse("PAYMENT_NOT_FOUND", "The payment reference was not found."));
});

app.MapGet("/v1/settlement/{date}", (string date) =>
{
    if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var settlementDate))
        return Results.BadRequest(new ErrorResponse("INVALID_DATE", "Date must use YYYY-MM-DD."));
    var items = payments.Values.Where(p => DateOnly.FromDateTime(p.CreatedAt.UtcDateTime) == settlementDate).ToArray();
    return Results.Ok(new
    {
        date,
        currency = "EGP",
        paymentCount = items.Length,
        totalAmount = items.Sum(p => p.Amount),
        payments = items.Select(p => new { p.PaymentReference, p.BillerReference, amount = p.Amount, p.Status })
    });
});

app.MapPost("/_admin/fault", (FaultRequest request) =>
{
    if (request.Mode is not ("none" or "delay" or "http500"))
        return Results.BadRequest(new ErrorResponse("INVALID_FAULT_MODE", "Supported modes are none, delay, and http500."));
    if (request.Mode == "delay" && (request.DelaySeconds is null or < 1 or > 60))
        return Results.BadRequest(new ErrorResponse("INVALID_DELAY", "Delay must be between 1 and 60 seconds."));
    if (request.Operation is not ("all" or "inquiry" or "payment" or "status"))
        return Results.BadRequest(new ErrorResponse("INVALID_OPERATION", "Operation must be all, inquiry, payment, or status."));

    lock (faultLock)
    {
        faultMode = request.Mode;
        delaySeconds = request.Mode == "delay" ? request.DelaySeconds!.Value : 0;
        faultOperation = request.Mode == "none" ? "all" : request.Operation;
    }
    return Results.Ok(new { mode = faultMode, delaySeconds, operation = faultOperation });
});

app.MapGet("/_admin/fault", () =>
{
    lock (faultLock) return Results.Ok(new { mode = faultMode, delaySeconds, operation = faultOperation });
});

app.Run();

async Task ApplyFaultAsync(string operation, CancellationToken cancellationToken)
{
    string mode;
    int delay;
    string selectedOperation;
    lock (faultLock) { mode = faultMode; delay = delaySeconds; selectedOperation = faultOperation; }
    if (selectedOperation != "all" && selectedOperation != operation) return;
    if (mode == "delay") await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken);
    if (mode == "http500") throw new BillerUnavailableException(operation);
}

public partial class Program { }
record Bill(string MeterNumber, string CustomerName, string BillReference, decimal Amount, string Currency, string DueDate, string Status);
record PaymentRequest(string PaymentReference, string MeterNumber, string BillReference, decimal Amount, string Currency);
record Payment(string PaymentReference, string BillerReference, string Status, string Message, decimal Amount, string MeterNumber, DateTimeOffset CreatedAt);
record ErrorResponse(string Code, string Message);
record FaultRequest(string Mode, int? DelaySeconds, string Operation = "all");
class BillerUnavailableException(string operation) : Exception($"ElectroCo is unavailable during {operation}.");
