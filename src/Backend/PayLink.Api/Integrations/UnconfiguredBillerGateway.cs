using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;

namespace PayLink.Api.Integrations;

/// <summary>
/// Fail-closed fallback used until the provider-specific BillerIntegration adapters are registered.
/// This never simulates a successful inquiry or payment.
/// </summary>
internal sealed class UnconfiguredBillerGateway : IBillerGateway
{
    private const string FailureCode = "BILLER_ADAPTER_NOT_CONFIGURED";
    private const string FailureMessage =
        "No provider adapter is registered. Payment operations are unavailable until BillerIntegration is configured.";

    public Task<OperationResult<BillerInquiryResult>> InquireAsync(
        BillerInquiryRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(OperationResult<BillerInquiryResult>.Failure(FailureCode, FailureMessage));

    public Task<OperationResult<BillerPaymentResult>> PayAsync(
        BillerPaymentRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(OperationResult<BillerPaymentResult>.Failure(FailureCode, FailureMessage));

    public Task<OperationResult<BillerPaymentStatus>> CheckStatusAsync(
        BillerStatusRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(OperationResult<BillerPaymentStatus>.Failure(FailureCode, FailureMessage));
}
