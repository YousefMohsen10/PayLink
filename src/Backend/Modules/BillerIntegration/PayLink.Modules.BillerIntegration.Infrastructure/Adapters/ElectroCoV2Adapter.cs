using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.Modules.BillerIntegration.Application.Abstractions;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Adapters;

/// <summary>ElectroCo v2 boundary: renamed fields, integer piasters and HMAC signing stay outside core modules.</summary>
public sealed class ElectroCoV2Adapter(HttpClient client, string signingSecret) : IBillerAdapter
{
    public string BillerCode => "ELECTROCO";

    public async Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
    {
        var payload = new { service_code = request.ServiceCode, meter_id = request.Inputs.GetValueOrDefault("meterNumber") };
        var body = await SendAsync<ElectroCoV2InquiryResponse>(HttpMethod.Post, "/api/v2/inquiries", payload, cancellationToken);
        return new BillerInquiryResult(body.AmountPiasters / 100m, body.Currency ?? "EGP", body.CustomerName, body.Reference ?? string.Empty);
    }

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        var amountPiasters = decimal.ToInt64(decimal.Round(request.Amount * 100m, 0, MidpointRounding.AwayFromZero));
        var payload = new { payment_reference = request.PaymentReference, service_code = request.ServiceCode, meter_id = request.Inputs.GetValueOrDefault("meterNumber"), amount_piasters = amountPiasters };
        var body = await SendAsync<ElectroCoV2PaymentResponse>(HttpMethod.Post, "/api/v2/payments", payload, cancellationToken);
        return new BillerPaymentResult(ParseStatus(body.Status), body.Reference, body.Message);
    }

    public async Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
    {
        var body = await SendAsync<ElectroCoV2PaymentResponse>(HttpMethod.Get, $"/api/v2/payments/{Uri.EscapeDataString(request.PaymentReference)}", null, cancellationToken);
        return ParseStatus(body.Status);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string route, object? payload, CancellationToken cancellationToken)
    {
        var json = payload is null ? string.Empty : JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(method, route);
        if (payload is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes($"{method.Method}\n{route}\n{json}"))).ToLowerInvariant();
        request.Headers.Add("X-ElectroCo-Signature", signature);
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken) ?? throw new HttpRequestException("ElectroCo v2 returned an empty response.");
    }

    private static BillerPaymentStatus ParseStatus(string? status) => status?.ToLowerInvariant() switch { "completed" or "paid" or "success" => BillerPaymentStatus.Completed, "failed" or "rejected" => BillerPaymentStatus.Failed, "accepted" or "pending" => BillerPaymentStatus.Accepted, _ => BillerPaymentStatus.Unknown };
    private sealed record ElectroCoV2InquiryResponse(long AmountPiasters, string? Currency, string? CustomerName, string? Reference);
    private sealed record ElectroCoV2PaymentResponse(string? Status, string? Reference, string? Message);
}
