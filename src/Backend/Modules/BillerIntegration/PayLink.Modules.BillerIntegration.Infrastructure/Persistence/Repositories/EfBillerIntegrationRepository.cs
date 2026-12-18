using Microsoft.EntityFrameworkCore;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence.Repositories;

public sealed class EfBillerIntegrationRepository(BillerIntegrationDbContext dbContext) : IBillerIntegrationRepository
{
    public Task<BillerTransaction?> GetTransactionAsync(string paymentReference, CancellationToken cancellationToken = default) =>
        dbContext.BillerTransactions.Include(transaction => transaction.RetrySchedules)
            .FirstOrDefaultAsync(transaction => transaction.PaymentReference == paymentReference, cancellationToken);

    public Task<BillerCallbackLog?> GetCallbackAsync(string billerCode, string paymentReference, string externalCallbackId, CancellationToken cancellationToken = default) =>
        dbContext.BillerCallbackLogs.FirstOrDefaultAsync(log => log.BillerCode == billerCode && log.PaymentReference == paymentReference && log.ExternalCallbackId == externalCallbackId, cancellationToken);

    public async Task<IReadOnlyList<BillerRetrySchedule>> GetDueRetriesAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        await dbContext.BillerRetrySchedules.Include(schedule => schedule.BillerTransaction)
            .Where(schedule => schedule.Outcome == BillerRetryOutcome.Pending && schedule.ScheduledAtUtc <= utcNow)
            .OrderBy(schedule => schedule.ScheduledAtUtc).ToListAsync(cancellationToken);

    public async Task AddTransactionAsync(BillerTransaction transaction, CancellationToken cancellationToken = default) => await dbContext.BillerTransactions.AddAsync(transaction, cancellationToken);
    public async Task AddCallbackAsync(BillerCallbackLog callback, CancellationToken cancellationToken = default) => await dbContext.BillerCallbackLogs.AddAsync(callback, cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
