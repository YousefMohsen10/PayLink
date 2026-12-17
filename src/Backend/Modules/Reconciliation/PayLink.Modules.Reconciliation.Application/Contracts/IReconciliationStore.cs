using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application.Contracts;

public interface IReconciliationStore
{
    Task SaveReportAsync(ReconciliationReport report, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReconciliationReport>> GetReportsAsync(DateOnly businessDate, CancellationToken cancellationToken = default);
}
