using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.DTOs;

namespace PayLink.Modules.PaymentProcessing.Application.Services;

public sealed class PaymentOrchestratorService(
    IPaymentRepository repository,
    IBillerCatalog billerCatalog,
    IFeeCalculator feeCalculator,
    IFraudAssessment fraudAssessment,
    IWalletOperations walletOperations,
    IBillerGateway billerGateway,
    IIntegrationEventPublisher eventPublisher,
    IDateTimeProvider dateTimeProvider,
    IAuditLogger? auditLogger = null)
{
    public Task<PayBillExecutionResult> PayBillAsync(
        PayBillCommand command,
        Guid payerAccountId,
        string payerRole,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BillInquiryResponseDto> InquireBillAsync(
        BillInquiryCommand command,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<PaymentResponseDto> ResolveAsyncOutcomeAsync(
        string paymentReference,
        BillerPaymentStatus outcome,
        string? billerReference,
        string? reason,
        string actorType,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
