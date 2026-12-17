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
