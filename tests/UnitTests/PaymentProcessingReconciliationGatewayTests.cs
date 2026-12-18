using Microsoft.Extensions.DependencyInjection;
using PayLink.Api.Integrations;
using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.Reconciliation.Application.Contracts;
using Xunit;

namespace PayLink.UnitTests;

public sealed class PaymentProcessingReconciliationGatewayTests
{
    [Fact]
    public async Task Settlement_resolution_uses_payment_orchestrator_to_capture_unknown_payment_hold()
    {
        var payment = UnknownPayment("PLK-SETTLED");
        var repository = new FakePaymentRepository(payment);
        var wallet = new FakeWalletOperations();
        using var provider = CreateProvider(repository, wallet);
        var gateway = new PaymentProcessingReconciliationGateway(repository, provider);

        await gateway.ResolveUnknownAsCompletedAsync(payment.PaymentReference);

        Assert.Equal(PaymentState.Completed, payment.State);
        Assert.Equal(1, wallet.CaptureCount);
        Assert.Equal(0, wallet.ReleaseCount);
    }

    [Fact]
    public async Task Complete_settlement_file_resolution_releases_hold_through_payment_orchestrator()
    {
        var payment = UnknownPayment("PLK-NOT-SETTLED");
        var repository = new FakePaymentRepository(payment);
        var wallet = new FakeWalletOperations();
        using var provider = CreateProvider(repository, wallet);
        var gateway = new PaymentProcessingReconciliationGateway(repository, provider);

        await gateway.ResolveUnknownAsFailedAsync(payment.PaymentReference, "Absent from complete settlement file.");

        Assert.Equal(PaymentState.Refunded, payment.State);
        Assert.Equal(0, wallet.CaptureCount);
        Assert.Equal(1, wallet.ReleaseCount);
    }

    [Fact]
    public async Task Gateway_does_not_send_already_terminal_payment_back_through_resolution()
    {
        var payment = UnknownPayment("PLK-ALREADY-DONE");
        payment.Complete("BILLER-REF", DateTimeOffset.Parse("2026-12-17T12:00:00Z"));
        var repository = new FakePaymentRepository(payment);
        var gateway = new PaymentProcessingReconciliationGateway(repository, new ServiceCollection().BuildServiceProvider());

        await gateway.ResolveUnknownAsFailedAsync(payment.PaymentReference, "late settlement outcome");

        Assert.Equal(PaymentState.Completed, payment.State);
    }

    private static ServiceProvider CreateProvider(FakePaymentRepository repository, FakeWalletOperations wallet)
    {
        var services = new ServiceCollection();
        services.AddSingleton<PaymentOrchestratorService>(new PaymentOrchestratorService(
            repository, null!, null!, null!, wallet, null!, new FakeEventPublisher(),
            new FixedDateTimeProvider(DateTimeOffset.Parse("2026-12-17T12:00:00Z"))));
        return services.BuildServiceProvider();
    }

    private static Payment UnknownPayment(string reference)
    {
        var at = DateTimeOffset.Parse("2026-12-17T10:00:00Z");
        var payment = Payment.Initiate(Guid.NewGuid(), Guid.NewGuid(), "AquaCo", "WATER", reference, 100m, 2.5m, 0m, 0m, at);
        payment.HoldFunds(at.AddSeconds(1));
        payment.SendToBiller(at.AddSeconds(2));
        payment.MarkUnknown("Timeout", at.AddSeconds(12));
        payment.IncrementRetryCount(at.AddMinutes(1));
        payment.IncrementRetryCount(at.AddMinutes(5));
        payment.IncrementRetryCount(at.AddMinutes(15));
        return payment;
    }

    private sealed class FixedDateTimeProvider(DateTimeOffset now) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = now;
    }

    private sealed class FakeEventPublisher : IIntegrationEventPublisher
    {
        public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
            where TEvent : IIntegrationEvent => Task.CompletedTask;
    }

    private sealed class FakeWalletOperations : IWalletOperations
    {
        public int CaptureCount { get; private set; }
        public int ReleaseCount { get; private set; }
        public Task<WalletBalances> GetBalancesAsync(Guid accountId, CancellationToken cancellationToken = default) => Task.FromResult(new WalletBalances(0m, 0m));
        public Task<OperationResult<WalletHoldResult>> PlaceHoldAsync(WalletHoldRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(OperationResult<WalletHoldResult>.Success(new WalletHoldResult(Guid.NewGuid(), 0m, request.Amount)));
        public Task<OperationResult> CaptureHoldAsync(Guid paymentId, CancellationToken cancellationToken = default) { CaptureCount++; return Task.FromResult(OperationResult.Success()); }
        public Task<OperationResult> ReleaseHoldAsync(Guid paymentId, CancellationToken cancellationToken = default) { ReleaseCount++; return Task.FromResult(OperationResult.Success()); }
        public Task<OperationResult> CreditRefundAsync(WalletRefundRequest request, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult.Success());
    }

    private sealed class FakePaymentRepository(Payment payment) : IPaymentRepository
    {
        public Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.FromResult(payment.PaymentId == paymentId ? payment : null);
        public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default) => Task.FromResult(payment.PaymentReference == paymentReference ? payment : null);
        public Task<IReadOnlyList<Payment>> GetForReconciliationAsync(DateTimeOffset startUtc, DateTimeOffset endUtcExclusive, string? billerCode, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Payment>>([payment]);
        public Task<IReadOnlyList<Payment>> GetByReferencesAsync(IReadOnlyCollection<string> paymentReferences, string billerCode, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Payment>>(paymentReferences.Contains(payment.PaymentReference) ? [payment] : []);
        public Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(Guid accountId, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<IdempotencyRecord?>(null);
        public Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<RefundRequest?> GetRefundRequestByIdAsync(Guid refundRequestId, CancellationToken cancellationToken = default) => Task.FromResult<RefundRequest?>(null);
        public Task<IReadOnlyList<RefundRequest>> GetRefundRequestsByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RefundRequest>>([]);
        public Task AddRefundRequestAsync(RefundRequest refundRequest, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
