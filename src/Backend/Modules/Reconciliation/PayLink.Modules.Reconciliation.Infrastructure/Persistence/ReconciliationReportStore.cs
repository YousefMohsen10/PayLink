using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence;

public sealed class ReconciliationReportStore(ReconciliationDbContext dbContext) : IReconciliationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task SaveReportAsync(ReconciliationReport report, CancellationToken cancellationToken = default)
    {
        var stored = new StoredReconciliationReport
        {
            ReportId = report.ReportId,
            BillerCode = report.BillerCode,
            BusinessDate = report.BusinessDate,
            PayloadJson = JsonSerializer.Serialize(report, JsonOptions)
        };
        dbContext.Reports.Add(stored);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReconciliationReport>> GetReportsAsync(DateOnly businessDate, CancellationToken cancellationToken = default)
    {
        var payloads = await dbContext.Reports.AsNoTracking()
            .Where(x => x.BusinessDate == businessDate)
            .Select(x => x.PayloadJson)
            .ToListAsync(cancellationToken);
        return payloads.Select(payload => JsonSerializer.Deserialize<ReconciliationReport>(payload, JsonOptions)!)
            .Where(report => report is not null).ToArray();
    }
}
