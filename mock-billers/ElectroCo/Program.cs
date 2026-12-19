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
var allowRepeatPayments = string.Equals(Environment.GetEnvironmentVariable("ELECTROCO_ALLOW_REPEAT_PAYMENTS"), "true", StringComparison.OrdinalIgnoreCase);

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "ElectroCo" }));

// PayLink's configured adapter contract. Native mock routes remain available for provider checks.
app.MapPost("/api/v1/inquiries", (AdapterInquiryRequest request) =>
{
    var rawMeter = request.Inputs.GetValueOrDefault("meterNumber") ?? string.Empty;
    var meter = rawMeter.StartsWith("MTR-", StringComparison.OrdinalIgnoreCase) ? rawMeter : $"MTR-{rawMeter}";
    return bills.TryGetValue(meter, out var bill)
        ? Results.Ok(new { amount = bill.Amount, currency = bill.Currency, customerName = bill.CustomerName, reference = bill.BillReference })
        : Results.NotFound(new { code = "METER_NOT_FOUND", message = "The meter number was not found." });
});

app.MapPost("/api/v1/payments", (AdapterPaymentRequest request) =>
{
    var rawMeter = request.Inputs.GetValueOrDefault("meterNumber") ?? string.Empty;
    var meter = rawMeter.StartsWith("MTR-", StringComparison.OrdinalIgnoreCase) ? rawMeter : $"MTR-{rawMeter}";
    lock (paymentLock)
    {
        if (payments.TryGetValue(request.PaymentReference, out var existing))
            return Results.Ok(new { status = existing.Status, reference = existing.BillerReference, message = existing.Message });
        if (!bills.TryGetValue(meter, out var bill))
            return Results.NotFound(new { code = "METER_NOT_FOUND", message = "The meter number was not found." });
        if (bill.Status == "paid" && !allowRepeatPayments)
            return Results.UnprocessableEntity(new { code = "INVOICE_ALREADY_PAID", message = "The invoice has already been paid." });
        if (request.Amount != bill.Amount)
            return Results.UnprocessableEntity(new { code = "AMOUNT_MISMATCH", message = "The amount does not match the invoice." });
        var payment = new Payment(request.PaymentReference, $"ECO-PAY-{Guid.NewGuid():N}", "completed", "Payment completed.", bill.Amount, meter, DateTimeOffset.UtcNow);
        payments.TryAdd(request.PaymentReference, payment);
        if (!allowRepeatPayments) bills[meter] = bill with { Status = "paid" };
        return Results.Ok(new { status = payment.Status, reference = payment.BillerReference, message = payment.Message });
    }
});

const string v2SignatureHeader = "X-ElectroCo-Signature";
var v2Payments = new ConcurrentDictionary<string, Payment>(StringComparer.Ordinal);
var v2FaultLock = new object();
var v2FaultMode = "none";
var v2DelaySeconds = 0;
var v2FaultOperation = "all";

app.MapGet("/v2/bills/{meterId}", async (string meterId, CancellationToken cancellationToken) =>
{
    await ApplyV2FaultAsync("inquiry", cancellationToken);
    if (!bills.TryGetValue(meterId, out var bill))
        return Results.NotFound(new { errorCode = "METER_NOT_FOUND", errorMessage = "The meter identifier was not found." });

    return Results.Ok(new
    {
        meterId = bill.MeterNumber,
        customerName = bill.CustomerName,
        invoiceId = bill.BillReference,
        amountPiasters = decimal.ToInt64(bill.Amount * 100m),
        currencyCode = bill.Currency,
        dueDate = bill.DueDate,
        paymentStatus = bill.Status
    });
});

app.MapPost("/v2/payments", async (HttpRequest httpRequest, CancellationToken cancellationToken) =>
{
    using var bodyBuffer = new MemoryStream();
    await httpRequest.Body.CopyToAsync(bodyBuffer, cancellationToken);
    var rawBody = bodyBuffer.ToArray();

    var secret = Environment.GetEnvironmentVariable("ELECTROCO_V2_HMAC_SECRET");
    if (string.IsNullOrWhiteSpace(secret))
        return Results.Problem("ElectroCo v2 request signing is not configured.", statusCode: 503);

    var suppliedSignature = httpRequest.Headers[v2SignatureHeader].ToString();
    if (!IsValidV2Signature(rawBody, suppliedSignature, secret))
        return Results.Json(new { errorCode = "INVALID_SIGNATURE", errorMessage = "The request signature is missing or invalid." }, statusCode: 401);

    V2PaymentRequest? request;
    try
    {
        request = System.Text.Json.JsonSerializer.Deserialize<V2PaymentRequest>(
            rawBody,
            new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }
    catch (System.Text.Json.JsonException)
    {
        return Results.BadRequest(new { errorCode = "INVALID_JSON", errorMessage = "The request body must contain valid JSON." });
    }

    if (request is null || string.IsNullOrWhiteSpace(request.ClientPaymentId) ||
        string.IsNullOrWhiteSpace(request.MeterId) || string.IsNullOrWhiteSpace(request.InvoiceId) ||
        request.AmountPiasters <= 0 || string.IsNullOrWhiteSpace(request.CurrencyCode))
        return Results.BadRequest(new { errorCode = "INVALID_REQUEST", errorMessage = "Client payment ID, meter ID, invoice ID, positive amount in piasters, and currency code are required." });

    await ApplyV2FaultAsync("payment", cancellationToken);
    lock (paymentLock)
    {
        if (v2Payments.TryGetValue(request.ClientPaymentId, out var existing))
            return Results.Ok(new
            {
                clientPaymentId = existing.PaymentReference,
                providerPaymentId = existing.BillerReference,
                paymentStatus = existing.Status,
                amountPiasters = decimal.ToInt64(existing.Amount * 100m),
                currencyCode = request.CurrencyCode
            });

        if (!bills.TryGetValue(request.MeterId, out var bill))
            return Results.NotFound(new { errorCode = "METER_NOT_FOUND", errorMessage = "The meter identifier was not found." });
        if (!string.Equals(request.InvoiceId, bill.BillReference, StringComparison.Ordinal))
            return Results.UnprocessableEntity(new { errorCode = "INVOICE_ID_MISMATCH", errorMessage = "The invoice identifier does not match." });
        if (!string.Equals(request.CurrencyCode, bill.Currency, StringComparison.OrdinalIgnoreCase) ||
            request.AmountPiasters != decimal.ToInt64(bill.Amount * 100m))
            return Results.UnprocessableEntity(new { errorCode = "AMOUNT_MISMATCH", errorMessage = "The amount in piasters or currency code does not match the invoice." });
    if (bill.Status == "paid" && !allowRepeatPayments)
            return Results.UnprocessableEntity(new { errorCode = "INVOICE_ALREADY_PAID", errorMessage = "The invoice has already been paid." });

        var payment = new Payment(
            request.ClientPaymentId,
            $"ECO-V2-PAY-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}",
            "completed",
            "Payment completed.",
            request.AmountPiasters / 100m,
            bill.MeterNumber,
            DateTimeOffset.UtcNow);
        var saved = v2Payments.GetOrAdd(request.ClientPaymentId, payment);
        bills[request.MeterId] = bill with { Status = "paid" };
        return Results.Ok(new
        {
            clientPaymentId = saved.PaymentReference,
            providerPaymentId = saved.BillerReference,
            paymentStatus = saved.Status,
            amountPiasters = request.AmountPiasters,
            currencyCode = request.CurrencyCode
        });
    }
});

app.MapGet("/v2/payments/{clientPaymentId}", async (string clientPaymentId, CancellationToken cancellationToken) =>
{
    await ApplyV2FaultAsync("status", cancellationToken);
    return v2Payments.TryGetValue(clientPaymentId, out var payment)
        ? Results.Ok(new
        {
            clientPaymentId = payment.PaymentReference,
            providerPaymentId = payment.BillerReference,
            paymentStatus = payment.Status,
            amountPiasters = decimal.ToInt64(payment.Amount * 100m)
        })
        : Results.NotFound(new { errorCode = "PAYMENT_NOT_FOUND", errorMessage = "The client payment ID was not found." });
});

app.MapPost("/_admin/v2/fault", (V2FaultRequest request) =>
{
    if (request.Mode is not ("none" or "delay" or "outage"))
        return Results.BadRequest(new { errorCode = "INVALID_FAULT_MODE", errorMessage = "Supported modes are none, delay, and outage." });
    if (request.Mode == "delay" && (request.DelaySeconds is null or < 1 or > 60))
        return Results.BadRequest(new { errorCode = "INVALID_DELAY", errorMessage = "Delay must be between 1 and 60 seconds." });
    if (request.Operation is not ("all" or "inquiry" or "payment" or "status"))
        return Results.BadRequest(new { errorCode = "INVALID_OPERATION", errorMessage = "Operation must be all, inquiry, payment, or status." });

    lock (v2FaultLock)
    {
        v2FaultMode = request.Mode;
        v2DelaySeconds = request.Mode == "delay" ? request.DelaySeconds!.Value : 0;
        v2FaultOperation = request.Mode == "none" ? "all" : request.Operation;
    }
    return Results.Ok(new { mode = v2FaultMode, delaySeconds = v2DelaySeconds, operation = v2FaultOperation });
});

app.MapGet("/_admin/v2/fault", () =>
{
    lock (v2FaultLock)
        return Results.Ok(new { mode = v2FaultMode, delaySeconds = v2DelaySeconds, operation = v2FaultOperation });
});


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
        if (!allowRepeatPayments)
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

bool IsValidV2Signature(byte[] rawBody, string suppliedSignature, string secret)
{
    if (string.IsNullOrWhiteSpace(suppliedSignature) || suppliedSignature.Length != 64)
        return false;

    var expectedBytes = System.Security.Cryptography.HMACSHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(secret), rawBody);
    var expectedSignature = Convert.ToHexString(expectedBytes).ToLowerInvariant();
    var suppliedBytes = System.Text.Encoding.UTF8.GetBytes(suppliedSignature.ToLowerInvariant());
    var expectedSignatureBytes = System.Text.Encoding.UTF8.GetBytes(expectedSignature);
    return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedSignatureBytes);
}

async Task ApplyV2FaultAsync(string operation, CancellationToken cancellationToken)
{
    string mode;
    int delay;
    string selectedOperation;
    lock (v2FaultLock)
    {
        mode = v2FaultMode;
        delay = v2DelaySeconds;
        selectedOperation = v2FaultOperation;
    }

    if (selectedOperation != "all" && selectedOperation != operation)
        return;
    if (mode == "delay")
        await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken);
    if (mode == "outage")
        throw new BillerUnavailableException($"v2 {operation}");
}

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
record AdapterInquiryRequest(string ServiceCode, Dictionary<string, string> Inputs);
record AdapterPaymentRequest(string PaymentReference, string ServiceCode, decimal Amount, Dictionary<string, string> Inputs);
class BillerUnavailableException(string operation) : Exception($"ElectroCo is unavailable during {operation}.");

record V2PaymentRequest(string ClientPaymentId, string MeterId, string InvoiceId, long AmountPiasters, string CurrencyCode);
record V2FaultRequest(string Mode, int? DelaySeconds, string Operation = "all");
