using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application;

public sealed class ReconciliationService(
    ISettlementFileParser parser,
    IReconciliationPaymentGateway payments,
    IReconciliationStore store,
    TimeProvider timeProvider,
    IAuditLogger? auditLogger = null)
{
    private static readonly TimeZoneInfo CairoTimeZone = ResolveCairoTimeZone();

    public async Task<ReconciliationReport> IngestAsync(Stream file, string fileName, string billerCode, DateOnly businessDate, bool isCompleteSettlementFile = false, CancellationToken cancellationToken = default)
    {
        var settlements = parser.Parse(file, fileName, billerCode);
        if (settlements.Any(x => !x.BillerCode.Equals(billerCode, StringComparison.OrdinalIgnoreCase)))
            throw new FormatException("Settlement file contains a record for a different biller.");
        if (settlements.Any(x => !x.CurrencyCode.Equals("EGP", StringComparison.OrdinalIgnoreCase)))
            throw new FormatException("Only EGP settlement records are supported.");
        if (settlements.Any(x => ToBusinessDate(x.SettledAtUtc) != businessDate))
            throw new FormatException("Settlement record dates must match the requested Cairo business date.");

        var internalPayments = await payments.GetPaymentsAsync(billerCode, businessDate, cancellationToken);
        var settlementPayments = await payments.GetPaymentsByReferencesAsync(
            settlements.Select(x => x.PaymentReference).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), billerCode, cancellationToken);
        var byReference = settlementPayments.ToDictionary(x => x.PaymentReference, StringComparer.OrdinalIgnoreCase);
        var discrepancies = new List<ReconciliationDiscrepancy>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var presentReferences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matched = 0;

        foreach (var row in settlements)
        {
            if (!seen.Add(row.PaymentReference))
            {
                discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.DuplicateSettlement, ReconciliationSeverity.Medium, null, row.Amount, "Settlement file contains the payment reference more than once."));
                continue;
            }
            presentReferences.Add(row.PaymentReference);
            var isSettled = IsSettled(row.Status);
            var isFailed = IsFailed(row.Status);
            if (!byReference.TryGetValue(row.PaymentReference, out var payment))
            {
                discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.UnmatchedSettlement, ReconciliationSeverity.Medium, null, row.Amount, "Biller settlement has no matching PayLink payment."));
                continue;
            }
            if (payment.Amount != row.Amount)
                discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.AmountMismatch, ReconciliationSeverity.High, payment.Amount, row.Amount, "Settlement amount does not exactly match the PayLink bill amount."));
            if (payment.Status is ReconciledPaymentStatus.Failed or ReconciledPaymentStatus.Refunded or ReconciledPaymentStatus.Rejected)
            {
                if (isSettled)
                {
                    discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.BillerSettledPayLinkFailed, ReconciliationSeverity.High, payment.Amount, row.Amount, "Biller reports settlement while PayLink records a failed or terminal payment; review required."));
                    continue;
                }
            }
            if (!isSettled && !isFailed) continue;
            if (payment.Status == ReconciledPaymentStatus.Completed && isFailed)
            {
                discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.StatusMismatch, ReconciliationSeverity.High, payment.Amount, row.Amount, "PayLink records completion while the biller settlement row reports failure."));
                continue;
            }
            if (isSettled && payment.Status is not (ReconciledPaymentStatus.Unknown or ReconciledPaymentStatus.Completed or ReconciledPaymentStatus.Failed or ReconciledPaymentStatus.Refunded or ReconciledPaymentStatus.Rejected))
            {
                discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.StatusMismatch, ReconciliationSeverity.High, payment.Amount, row.Amount, "Biller reports settlement while PayLink payment is not in a resolvable state."));
                continue;
            }
            if (payment.Amount != row.Amount) continue;
            if (payment.Status == ReconciledPaymentStatus.Unknown && isSettled)
            {
                if (payment.RetryCount >= 3)
                    await payments.ResolveUnknownAsCompletedAsync(payment.PaymentReference, cancellationToken);
                else
                {
                    discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.UnknownPaymentAwaitingRetries, ReconciliationSeverity.Medium,
                        payment.Amount, row.Amount, "Unknown payment has not completed the required three status re-queries."));
                    continue;
                }
            }
            else if (payment.Status == ReconciledPaymentStatus.Unknown && isFailed)
            {
                if (payment.RetryCount >= 3)
                    await payments.ResolveUnknownAsFailedAsync(payment.PaymentReference, "Biller settlement file confirms payment failure.", cancellationToken);
                else
                {
                    discrepancies.Add(new(row.PaymentReference, ReconciliationDiscrepancyType.UnknownPaymentAwaitingRetries, ReconciliationSeverity.Medium,
                        payment.Amount, row.Amount, "Unknown payment has not completed the required three status re-queries."));
                    continue;
                }
            }
            if (payment.Status is ReconciledPaymentStatus.Unknown or ReconciledPaymentStatus.Completed or ReconciledPaymentStatus.Failed or ReconciledPaymentStatus.Refunded) matched++;
        }

        foreach (var payment in internalPayments.Where(x => x.Status == ReconciledPaymentStatus.Completed && !presentReferences.Contains(x.PaymentReference)))
            discrepancies.Add(new(payment.PaymentReference, ReconciliationDiscrepancyType.PayLinkCompletedMissingInBiller,
                ReconciliationSeverity.High, payment.Amount, null, "PayLink records a completed payment missing from the biller settlement file."));

        foreach (var payment in internalPayments.Where(x => x.Status == ReconciledPaymentStatus.Unknown && !presentReferences.Contains(x.PaymentReference)))
        {
            discrepancies.Add(new(payment.PaymentReference, ReconciliationDiscrepancyType.UnknownPaymentMissingInBiller,
                ReconciliationSeverity.Medium, payment.Amount, null, "Unknown payment is absent from the settlement file."));
            if (isCompleteSettlementFile && payment.RetryCount >= 3)
                await payments.ResolveUnknownAsFailedAsync(payment.PaymentReference, "Absent from complete biller settlement file.", cancellationToken);
        }

        var report = new ReconciliationReport(Guid.NewGuid(), billerCode, businessDate, matched, discrepancies, timeProvider.GetUtcNow());
        await store.SaveReportAsync(report, cancellationToken);

        if (auditLogger is not null)
        {
            await auditLogger.LogAsync(
                new AuditEntry(
                    null,
                    "Reconciliation",
                    "ReconciliationReportGenerated",
                    "ReconciliationReport",
                    report.ReportId.ToString(),
                    null,
                    JsonSerializer.Serialize(new
                    {
                        billerCode = report.BillerCode,
                        businessDate = report.BusinessDate,
                        matchedCount = report.MatchedCount,
                        discrepancyCount = report.Discrepancies.Count
                    }),
                    report.GeneratedAtUtc,
                    Reason: $"Reconciled settlement file '{fileName}' for {report.BillerCode} on {report.BusinessDate:yyyy-MM-dd} ({report.MatchedCount} matched, {report.Discrepancies.Count} discrepancies)."),
                cancellationToken);
        }

        return report;
    }

    public async Task<DailyTotalsReport> GetDailyTotalsAsync(DateOnly businessDate, string? billerCode = null, CancellationToken cancellationToken = default)
    {
        var all = await payments.GetPaymentsAsync(billerCode, businessDate, cancellationToken);
        var totals = all.Where(x => billerCode is null || x.BillerCode.Equals(billerCode, StringComparison.OrdinalIgnoreCase))
            .GroupBy(x => x.BillerCode, StringComparer.OrdinalIgnoreCase)
            .Select(group => new BillerDailyTotals(group.Key,
                group.Count(x => x.Status == ReconciledPaymentStatus.Completed),
                group.Where(x => x.Status == ReconciledPaymentStatus.Completed).Sum(x => x.Amount),
                group.Where(x => x.Status == ReconciledPaymentStatus.Completed).Sum(x => x.ServiceFee),
                group.Where(x => x.Status == ReconciledPaymentStatus.Completed).Sum(x => x.AgentCommission),
                group.Count(x => x.Status is ReconciledPaymentStatus.Failed or ReconciledPaymentStatus.Rejected)))
            .OrderBy(x => x.BillerCode, StringComparer.OrdinalIgnoreCase).ToArray();
        if (billerCode is not null && totals.Length == 0)
            totals = [new BillerDailyTotals(billerCode, 0, 0m, 0m, 0m, 0)];
        return new DailyTotalsReport(businessDate, totals);
    }

    public Task<IReadOnlyList<ReconciliationReport>> GetReportsAsync(DateOnly businessDate, CancellationToken cancellationToken = default)
        => store.GetReportsAsync(businessDate, cancellationToken);

    private static bool IsSettled(string status) => status.Equals("settled", StringComparison.OrdinalIgnoreCase) || status.Equals("success", StringComparison.OrdinalIgnoreCase) || status.Equals("completed", StringComparison.OrdinalIgnoreCase);
    private static bool IsFailed(string status) => status.Equals("failed", StringComparison.OrdinalIgnoreCase) || status.Equals("rejected", StringComparison.OrdinalIgnoreCase) || status.Equals("notsettled", StringComparison.OrdinalIgnoreCase);
    private static DateOnly ToBusinessDate(DateTimeOffset utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utc, CairoTimeZone).DateTime);
    private static TimeZoneInfo ResolveCairoTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Egypt Standard Time"); }
    }
}
