namespace PayLink.Modules.Reconciliation.Domain.Entities;

public sealed record BillerDailyTotals(
    string BillerCode,
    int CompletedPaymentCount,
    decimal BillVolume,
    decimal ServiceFees,
    decimal AgentCommissions,
    int FailedOrRejectedCount);

public sealed record DailyTotalsReport(DateOnly BusinessDate, IReadOnlyList<BillerDailyTotals> Billers)
{
    public int CompletedPaymentCount => Billers.Sum(x => x.CompletedPaymentCount);
    public decimal BillVolume => Billers.Sum(x => x.BillVolume);
    public decimal ServiceFees => Billers.Sum(x => x.ServiceFees);
    public decimal AgentCommissions => Billers.Sum(x => x.AgentCommissions);
    public int FailedOrRejectedCount => Billers.Sum(x => x.FailedOrRejectedCount);
}

public sealed record ReconciliationReport(
    Guid ReportId,
    string BillerCode,
    DateOnly BusinessDate,
    int MatchedCount,
    IReadOnlyList<ReconciliationDiscrepancy> Discrepancies,
    DateTimeOffset GeneratedAtUtc);
