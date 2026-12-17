using System.Collections.Concurrent;
using System.Xml.Linq;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var bills = new ConcurrentDictionary<string, AquaBill>(StringComparer.OrdinalIgnoreCase);
bills["AQUA-200045"] = new("AQUA-200045", "Sample Customer", "AQUA-BILL-2026-0001", 180.00m, "EGP", false);
bills["AQUA-200046"] = new("AQUA-200046", "Another Customer", "AQUA-BILL-2026-0002", 120.00m, "EGP", false);
var payments = new ConcurrentDictionary<string, AquaPayment>(StringComparer.Ordinal);
var paymentLock = new object();
var refusePayments = false;
var faultLock = new object();
var fastMode = string.Equals(Environment.GetEnvironmentVariable("AQUACO_FAST_MODE"), "true", StringComparison.OrdinalIgnoreCase);
var latencySeconds = int.TryParse(Environment.GetEnvironmentVariable("AQUACO_LATENCY_SECONDS"), out var configured) ? Math.Clamp(configured, 2, 4) : 3;

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "AquaCo", fastMode, latencySeconds }));
app.MapPost("/_admin/fault", (AquaFaultRequest fault) =>
{
    lock (faultLock) refusePayments = fault.RefusePayments;
    return Results.Ok(new { refusePayments });
});
app.MapGet("/_admin/fault", () =>
{
    lock (faultLock) return Results.Ok(new { refusePayments });
});
app.MapPost("/", async (HttpRequest request, CancellationToken cancellationToken) =>
{
    XDocument document;
    try { document = await XDocument.LoadAsync(request.Body, LoadOptions.None, cancellationToken); }
    catch { return SoapFault("INVALID_XML", "The SOAP request is not valid XML.", 400); }

    var operation = document.Descendants().FirstOrDefault(e => e.Name.LocalName is "InquireBill" or "PayBill" or "GetPaymentStatus");
    if (operation is null) return SoapFault("OPERATION_NOT_SUPPORTED", "Supported operations are InquireBill, PayBill, and GetPaymentStatus.", 400);
    if (!fastMode && latencySeconds > 0) await Task.Delay(TimeSpan.FromSeconds(latencySeconds), cancellationToken);

    string Read(string name) => operation.Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value
        ?? operation.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value
        ?? string.Empty;

    if (operation.Name.LocalName == "InquireBill")
    {
        var account = Read("AccountNumber");
        if (!bills.TryGetValue(account, out var bill)) return SoapFault("BILL_NOT_FOUND", "The water account was not found.", 200);
        return SoapXml($"""
            <InquireBillResponse>
              <BillReference>{Escape(bill.BillReference)}</BillReference>
              <CustomerName>{Escape(bill.CustomerName)}</CustomerName>
              <Amount>{bill.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}</Amount>
              <Currency>{bill.Currency}</Currency>
              <Status>{(bill.IsPaid ? "paid" : "unpaid")}</Status>
            </InquireBillResponse>
            """);
    }

    if (operation.Name.LocalName == "PayBill")
    {
        var reference = Read("PaymentReference");
        var account = Read("AccountNumber");
        var billReference = Read("BillReference");
        var amountText = Read("Amount");
        var currency = Read("Currency");
        lock (faultLock)
            if (refusePayments) return SoapFault("BILLER_REFUSED", "The water provider refused the payment request.", 200);
        if (string.IsNullOrWhiteSpace(reference) || !decimal.TryParse(amountText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var amount))
            return SoapFault("INVALID_REQUEST", "Payment reference and a valid amount are required.", 200);
        lock (paymentLock)
        {
            if (payments.TryGetValue(reference, out var prior))
                return SoapXml($"<PayBillResponse><PaymentReference>{Escape(reference)}</PaymentReference><ProviderReference>{Escape(prior.ProviderReference)}</ProviderReference><Status>{prior.Status}</Status></PayBillResponse>");
            if (!bills.TryGetValue(account, out var bill)) return SoapFault("BILL_NOT_FOUND", "The water account was not found.", 200);
            if (bill.BillReference != billReference) return SoapFault("BILL_NOT_FOUND", "The bill reference was not found.", 200);
            if (bill.IsPaid) return SoapFault("BILL_ALREADY_PAID", "The bill has already been paid.", 200);
            if (!string.Equals(currency, bill.Currency, StringComparison.OrdinalIgnoreCase)) return SoapFault("CURRENCY_MISMATCH", "The currency does not match the bill.", 200);
            if (amount > bill.Amount) return SoapFault("AMOUNT_EXCEEDS_BILL", "The payment amount exceeds the outstanding bill amount.", 200);
            if (amount < bill.Amount) return SoapFault("AMOUNT_MISMATCH", "The payment amount must equal the outstanding bill amount.", 200);
            var payment = new AquaPayment(reference, $"AQUA-PAY-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}", "completed");
            var saved = payments.GetOrAdd(reference, payment);
            bills[account] = bill with { IsPaid = true };
            return SoapXml($"<PayBillResponse><PaymentReference>{Escape(reference)}</PaymentReference><ProviderReference>{Escape(saved.ProviderReference)}</ProviderReference><Status>{saved.Status}</Status></PayBillResponse>");
        }
    }

    var statusReference = Read("PaymentReference");
    return payments.TryGetValue(statusReference, out var status)
        ? SoapXml($"<GetPaymentStatusResponse><PaymentReference>{Escape(statusReference)}</PaymentReference><ProviderReference>{Escape(status.ProviderReference)}</ProviderReference><Status>{status.Status}</Status></GetPaymentStatusResponse>")
        : SoapFault("PAYMENT_NOT_FOUND", "The payment reference was not found.", 200);
});

app.Run();

IResult SoapXml(string body) => Results.Text($"<?xml version=\"1.0\" encoding=\"utf-8\"?><soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>{body}</soap:Body></soap:Envelope>", "text/xml; charset=utf-8");
IResult SoapFault(string code, string message, int statusCode) => Results.Text($"<?xml version=\"1.0\" encoding=\"utf-8\"?><soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body><soap:Fault><faultcode>soap:Client</faultcode><faultstring>{Escape(message)}</faultstring><detail><ErrorCode>{code}</ErrorCode></detail></soap:Fault></soap:Body></soap:Envelope>", "text/xml; charset=utf-8", statusCode: statusCode);
string Escape(string value) => System.Security.SecurityElement.Escape(value) ?? string.Empty;

public partial class Program { }
record AquaBill(string AccountNumber, string CustomerName, string BillReference, decimal Amount, string Currency, bool IsPaid);
record AquaPayment(string PaymentReference, string ProviderReference, string Status);
record AquaFaultRequest(bool RefusePayments);
