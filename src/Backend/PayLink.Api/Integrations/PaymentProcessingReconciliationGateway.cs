using Microsoft.Extensions.DependencyInjection;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Api.Integrations;

/// <summary>Composition-root adapter between Reconciliation and the payment-owned repository/orchestrator.</summary>
public sealed class PaymentProcessingReconciliationGateway(
    IPaymentRepository paymentRepository,
    IServiceProvider serviceProvider) : IReconciliationPaymentGateway
{
    private static readonly TimeZoneInfo CairoTimeZone = ResolveCairoTimeZone();

    public async Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsAsync(
        string? billerCode,
        DateOnly businessDate,
        CancellationToken cancellationToken = default)
    {
        var startUtc = ToUtcBoundary(businessDate);
        var endUtc = ToUtcBoundary(businessDate.AddDays(1));
        var payments = await paymentRepository.GetForReconciliationAsync(startUtc, endUtc, billerCode, cancellationToken);
        return payments.Select(ToSnapshot).ToArray();
    }

    public async Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsByReferencesAsync(
        IReadOnlyCollection<string> references,
        string billerCode,
        CancellationToken cancellationToken = default)
    {
        var payments = await paymentRepository.GetByReferencesAsync(references, billerCode, cancellationToken);
        return payments.Select(ToSnapshot).ToArray();
    }

    private static PaymentSnapshot ToSnapshot(PayLink.Modules.PaymentProcessing.Domain.Entities.Payment payment) => new(
            payment.PaymentId,
            payment.BillerCode,
            payment.PaymentReference,
            payment.BillAmount,
            payment.ServiceFee,
            payment.AgentCommission,
            payment.CreatedAtUtc,
            payment.State switch
            {
                PaymentState.Unknown => ReconciledPaymentStatus.Unknown,
                PaymentState.Completed => ReconciledPaymentStatus.Completed,
                PaymentState.Failed => ReconciledPaymentStatus.Failed,
                PaymentState.Refunded => ReconciledPaymentStatus.Refunded,
                PaymentState.Rejected => ReconciledPaymentStatus.Rejected,
                _ => ReconciledPaymentStatus.Other
            })
    { RetryCount = payment.RetryCount };

    public Task ResolveUnknownAsCompletedAsync(string paymentReference, CancellationToken cancellationToken = default)
        => ResolveUnknownAsync(paymentReference, BillerPaymentStatus.Completed, "Settlement file confirms biller settlement.", cancellationToken);

    public Task ResolveUnknownAsFailedAsync(string paymentReference, string reason, CancellationToken cancellationToken = default)
        => ResolveUnknownAsync(paymentReference, BillerPaymentStatus.Failed, reason, cancellationToken);

    private async Task ResolveUnknownAsync(string paymentReference, BillerPaymentStatus outcome, string reason, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByReferenceAsync(paymentReference, cancellationToken)
            ?? throw new InvalidOperationException($"Payment '{paymentReference}' was not found during reconciliation.");

        // This is a guarded resolution request. The orchestrator owns all state/ledger effects.
        if (payment.State != PaymentState.Unknown) return;
        if (payment.RetryCount < 3)
            throw new InvalidOperationException($"Payment '{paymentReference}' cannot be reconciled before all three status re-queries are exhausted.");

        var orchestrator = serviceProvider.GetRequiredService<PaymentOrchestratorService>();
        await orchestrator.ResolveAsyncOutcomeAsync(payment.PaymentReference, outcome, null, reason, "Reconciliation", cancellationToken);
    }

    private static DateTimeOffset ToUtcBoundary(DateOnly date)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localMidnight, CairoTimeZone), TimeSpan.Zero);
    }

    private static TimeZoneInfo ResolveCairoTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time"); }
    }
}
