using PayLink.BuildingBlocks.Application.Contracts;

namespace PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;

/// <summary>
/// Public protocol-neutral gateway for bill inquiry, payment submission, and status checks.
/// BillerIntegration owns provider-specific adapters and transport details.
/// </summary>
public interface IBillerGateway
{
    Task<OperationResult<BillerInquiryResult>> InquireAsync(
        BillerInquiryRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<BillerPaymentResult>> PayAsync(
        BillerPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<BillerPaymentStatus>> CheckStatusAsync(
        BillerStatusRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record BillerInquiryRequest(
    string BillerCode,
    string ServiceCode,
    IReadOnlyDictionary<string, string> Inputs);

public sealed record BillerInquiryResult(decimal BillAmount, string Currency, string? CustomerName, string BillerReference);

public sealed record BillerPaymentRequest(
    string BillerCode,
    string ServiceCode,
    string PaymentReference,
    decimal Amount,
    IReadOnlyDictionary<string, string> Inputs);

public sealed record BillerPaymentResult(BillerPaymentStatus Status, string? BillerReference, string? Message);

public sealed record BillerStatusRequest(string BillerCode, string PaymentReference);

public enum BillerPaymentStatus
{
    Completed,
    Failed,
    Accepted,
    Unknown
}
