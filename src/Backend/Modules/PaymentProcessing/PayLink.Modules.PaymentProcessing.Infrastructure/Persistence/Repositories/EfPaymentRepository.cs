using Microsoft.EntityFrameworkCore;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Domain.Entities;

namespace PayLink.Modules.PaymentProcessing.Infrastructure.Persistence.Repositories;

public sealed class EfPaymentRepository(PaymentProcessingDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
        dbContext.Payments
            .Include(p => p.StateHistory)
            .FirstOrDefaultAsync(p => p.PaymentId == paymentId, cancellationToken);

    public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default)
    {
        var normalized = paymentReference.Trim();
        return dbContext.Payments
            .Include(p => p.StateHistory)
            .FirstOrDefaultAsync(p => p.PaymentReference == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Payment>> GetForReconciliationAsync(
        DateTimeOffset startUtc,
        DateTimeOffset endUtcExclusive,
        string? billerCode,
        CancellationToken cancellationToken = default)
    {
        if (startUtc.Offset != TimeSpan.Zero || endUtcExclusive.Offset != TimeSpan.Zero || endUtcExclusive <= startUtc)
            throw new ArgumentException("Reconciliation query bounds must be a valid UTC interval.");

        var query = dbContext.Payments.AsNoTracking()
            .Where(payment => payment.CreatedAtUtc >= startUtc && payment.CreatedAtUtc < endUtcExclusive);
        if (!string.IsNullOrWhiteSpace(billerCode))
        {
            var normalizedBiller = billerCode.Trim().ToUpperInvariant();
            query = query.Where(payment => payment.BillerCode == normalizedBiller);
        }

        return await query.OrderBy(payment => payment.PaymentReference).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Payment>> GetByReferencesAsync(
        IReadOnlyCollection<string> paymentReferences,
        string billerCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paymentReferences);
        ArgumentException.ThrowIfNullOrWhiteSpace(billerCode);
        if (paymentReferences.Count == 0) return [];

        var normalizedReferences = paymentReferences.Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var normalizedBiller = billerCode.Trim().ToUpperInvariant();
        var matches = new List<Payment>();
        foreach (var batch in normalizedReferences.Chunk(1000))
        {
            var batchMatches = await dbContext.Payments.AsNoTracking()
                .Where(payment => payment.BillerCode == normalizedBiller && batch.Contains(payment.PaymentReference))
                .ToListAsync(cancellationToken);
            matches.AddRange(batchMatches);
        }
        return matches.OrderBy(payment => payment.PaymentReference, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default) =>
        await dbContext.Payments.AddAsync(payment, cancellationToken);

    public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(
        Guid accountId,
        string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => r.AccountId == accountId && r.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) =>
        await dbContext.IdempotencyRecords.AddAsync(record, cancellationToken);

    public Task<RefundRequest?> GetRefundRequestByIdAsync(Guid refundRequestId, CancellationToken cancellationToken = default) =>
        dbContext.RefundRequests.FirstOrDefaultAsync(r => r.RefundRequestId == refundRequestId, cancellationToken);

    public async Task<IReadOnlyList<RefundRequest>> GetRefundRequestsByPaymentIdAsync(
        Guid paymentId,
        CancellationToken cancellationToken = default) =>
        await dbContext.RefundRequests
            .Where(r => r.PaymentId == paymentId)
            .OrderBy(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddRefundRequestAsync(RefundRequest refundRequest, CancellationToken cancellationToken = default) =>
        await dbContext.RefundRequests.AddAsync(refundRequest, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
