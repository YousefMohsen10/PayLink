using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence;

public sealed class ReconciliationSettlementProcessor(ReconciliationDbContext dbContext) : ISettlementProcessor
{
    public async Task<bool> RecordPaymentOutcomeAsync(PaymentOutcomeProjection outcome, CancellationToken cancellationToken = default)
    {
        if (await dbContext.PaymentOutcomes.AnyAsync(item => item.EventId == outcome.EventId, cancellationToken)) return false;
        dbContext.PaymentOutcomes.Add(new StoredPaymentOutcome
        {
            EventId = outcome.EventId,
            PaymentId = outcome.PaymentId,
            AccountId = outcome.AccountId,
            PaymentReference = outcome.PaymentReference,
            BillerName = outcome.BillerName,
            BillAmount = outcome.BillAmount,
            ServiceFee = outcome.ServiceFee,
            TotalAmount = outcome.TotalAmount,
            Outcome = outcome.Outcome,
            OccurredAtUtc = outcome.OccurredAtUtc
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            foreach (var entry in dbContext.ChangeTracker.Entries<StoredPaymentOutcome>().Where(x => x.State == EntityState.Added))
                entry.State = EntityState.Detached;
            if (await dbContext.PaymentOutcomes.AnyAsync(item => item.EventId == outcome.EventId, cancellationToken)) return false;
            throw;
        }
    }
}
