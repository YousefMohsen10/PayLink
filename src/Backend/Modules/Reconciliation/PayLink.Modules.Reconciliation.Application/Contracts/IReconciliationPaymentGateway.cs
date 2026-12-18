using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application.Contracts;

/// <summary>Cross-module port. Implementations must use PaymentProcessing commands for mutations.</summary>
public interface IReconciliationPaymentGateway
{
    /// <param name="billerCode">A biller filter, or null to return payments for all billers.</param>
    Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsAsync(string? billerCode, DateOnly businessDate, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsByReferencesAsync(IReadOnlyCollection<string> references, string billerCode, CancellationToken cancellationToken = default);
    Task ResolveUnknownAsCompletedAsync(string paymentReference, CancellationToken cancellationToken = default);
    Task ResolveUnknownAsFailedAsync(string paymentReference, string reason, CancellationToken cancellationToken = default);
}
