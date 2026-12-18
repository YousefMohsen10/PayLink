using System.Globalization;
using System.Xml.Linq;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.Modules.BillerIntegration.Application.Abstractions;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Adapters;

public sealed class AquaCoAdapter(HttpClient client) : IBillerAdapter
{
    public string BillerCode => "AQUACO";

    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
    {
        var xml = await PostSoapAsync("Inquiry", $"<ServiceCode>{Escape(request.ServiceCode)}</ServiceCode><AccountNumber>{Escape(Input(request, "accountNumber"))}</AccountNumber>", cancellationToken);
        return new BillerInquiryResult(Decimal(xml, "Amount"), Text(xml, "Currency") ?? "EGP", Text(xml, "CustomerName"), Text(xml, "Reference") ?? string.Empty);
    }

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var xml = await PostSoapAsync("Pay", $"<PaymentReference>{Escape(request.PaymentReference)}</PaymentReference><Amount>{request.Amount.ToString("F2", CultureInfo.InvariantCulture)}</Amount><AccountNumber>{Escape(Input(request, "accountNumber"))}</AccountNumber>", cancellationToken);
        return new BillerPaymentResult(ParseStatus(Text(xml, "Status")), Text(xml, "Reference"), Text(xml, "Message"));
    }

    public async Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
        => ParseStatus(Text(await PostSoapAsync("Status", $"<PaymentReference>{Escape(request.PaymentReference)}</PaymentReference>", cancellationToken), "Status"));

    private async Task<XDocument> PostSoapAsync(string operation, string body, CancellationToken cancellationToken)
    {
        var envelope = $"<?xml version=\"1.0\"?><soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body><{operation}>{body}</{operation}></soap:Body></soap:Envelope>";
        using var response = await client.PostAsync("/soap", new StringContent(envelope, System.Text.Encoding.UTF8, "text/xml"), cancellationToken);
        response.EnsureSuccessStatusCode();
        return XDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    private static string Input(BillerInquiryRequest request, string name) => request.Inputs.TryGetValue(name, out var value) ? value : string.Empty;
    private static string Input(BillerPaymentRequest request, string name) => request.Inputs.TryGetValue(name, out var value) ? value : string.Empty;
    private static string? Text(XDocument xml, string name) => xml.Descendants().FirstOrDefault(element => element.Name.LocalName == name)?.Value;
    private static decimal Decimal(XDocument xml, string name) => decimal.Parse(Text(xml, name) ?? "0", CultureInfo.InvariantCulture);
    private static string Escape(string value) => System.Security.SecurityElement.Escape(value) ?? string.Empty;
    private static BillerPaymentStatus ParseStatus(string? status) => status?.ToLowerInvariant() switch { "paid" or "completed" or "success" => BillerPaymentStatus.Completed, "failed" or "rejected" => BillerPaymentStatus.Failed, "accepted" or "pending" => BillerPaymentStatus.Accepted, _ => BillerPaymentStatus.Unknown };
}
