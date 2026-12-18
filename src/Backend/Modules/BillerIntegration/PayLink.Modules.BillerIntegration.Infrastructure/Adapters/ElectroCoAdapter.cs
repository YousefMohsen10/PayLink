using System.Net.Http.Json;
using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.Modules.BillerIntegration.Application.Abstractions;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Adapters;

public sealed class ElectroCoAdapter(HttpClient client) : IBillerAdapter
{
    public string BillerCode => "ELECTROCO";

    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/inquiries", new { serviceCode = request.ServiceCode, inputs = request.Inputs }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ElectroCoInquiryResponse>(cancellationToken: cancellationToken) ?? throw new HttpRequestException("ElectroCo returned an empty inquiry response.");
        return new BillerInquiryResult(body.Amount, body.Currency ?? "EGP", body.CustomerName, body.Reference ?? string.Empty);
    }

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/payments", new { paymentReference = request.PaymentReference, serviceCode = request.ServiceCode, amount = request.Amount, inputs = request.Inputs }, cancellationToken);
        if (!response.IsSuccessStatusCode) return new BillerPaymentResult(BillerPaymentStatus.Failed, null, $"ElectroCo returned {(int)response.StatusCode}.");
        var body = await response.Content.ReadFromJsonAsync<ElectroCoPaymentResponse>(cancellationToken: cancellationToken) ?? new ElectroCoPaymentResponse("unknown", null, "Empty response");
        return new BillerPaymentResult(ParseStatus(body.Status), body.Reference, body.Message);
    }

    public async Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
    {
        var body = await client.GetFromJsonAsync<ElectroCoPaymentResponse>($"/api/v1/payments/{Uri.EscapeDataString(request.PaymentReference)}", cancellationToken);
        return body is null ? BillerPaymentStatus.Unknown : ParseStatus(body.Status);
    }

    private static BillerPaymentStatus ParseStatus(string? status) => status?.ToLowerInvariant() switch
    {
        "completed" or "paid" or "success" => BillerPaymentStatus.Completed,
        "failed" or "rejected" => BillerPaymentStatus.Failed,
        "accepted" or "pending" => BillerPaymentStatus.Accepted,
        _ => BillerPaymentStatus.Unknown
    };

    private sealed record ElectroCoInquiryResponse(decimal Amount, string? Currency, string? CustomerName, string? Reference);
    private sealed record ElectroCoPaymentResponse(string? Status, string? Reference, string? Message);
}
