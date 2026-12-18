using PayLink.Modules.PaymentProcessing.Domain.Entities;

namespace PayLink.Modules.PaymentProcessing.Application.Abstractions;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetForReconciliationAsync(
        DateTimeOffset startUtc,
        DateTimeOffset endUtcExclusive,
        string? billerCode,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetByReferencesAsync(
        IReadOnlyCollection<string> paymentReferences,
        string billerCode,
        CancellationToken cancellationToken = default);
    Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default);

    Task<IdempotencyRecord?> GetIdempotencyRecordAsync(
        Guid accountId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
    Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default);

    Task<RefundRequest?> GetRefundRequestByIdAsync(Guid refundRequestId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RefundRequest>> GetRefundRequestsByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task AddRefundRequestAsync(RefundRequest refundRequest, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
