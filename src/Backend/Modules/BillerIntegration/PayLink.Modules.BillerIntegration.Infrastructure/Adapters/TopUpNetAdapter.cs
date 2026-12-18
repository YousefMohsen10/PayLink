using System.Net.Http.Json;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.Modules.BillerIntegration.Application.Abstractions;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Adapters;

public sealed class TopUpNetAdapter(HttpClient client) : IBillerAdapter
{
    public string BillerCode => "TOPUPNET";

    public Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new BillerInquiryResult(0m, "EGP", null, string.Empty));

    public async Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await client.PostAsJsonAsync("/api/topups", new { paymentReference = request.PaymentReference, amount = request.Amount, phoneNumber = request.Inputs.GetValueOrDefault("phoneNumber") }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<TopUpNetResponse>(cancellationToken: cancellationToken) ?? new TopUpNetResponse("unknown", null, "Empty response");
        return new BillerPaymentResult(ParseStatus(body.Status), body.Reference, body.Message);
    }

    public async Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
    {
        var body = await client.GetFromJsonAsync<TopUpNetResponse>($"/api/topups/{Uri.EscapeDataString(request.PaymentReference)}", cancellationToken);
        return body is null ? BillerPaymentStatus.Unknown : ParseStatus(body.Status);
    }

    private static BillerPaymentStatus ParseStatus(string? status) => status?.ToLowerInvariant() switch { "success" or "completed" => BillerPaymentStatus.Completed, "failed" => BillerPaymentStatus.Failed, "accepted" or "pending" => BillerPaymentStatus.Accepted, _ => BillerPaymentStatus.Unknown };
    private sealed record TopUpNetResponse(string? Status, string? Reference, string? Message);
}
