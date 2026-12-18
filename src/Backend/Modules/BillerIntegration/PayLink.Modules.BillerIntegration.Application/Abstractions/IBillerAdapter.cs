using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;

namespace PayLink.Modules.BillerIntegration.Application.Abstractions;

public interface IBillerAdapter
{
    string BillerCode { get; }
    Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default);
    Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default);
    Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default);
}
