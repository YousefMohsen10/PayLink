using System.Text;
using PayLink.Modules.Reconciliation.Application;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;
using Xunit;

namespace PayLink.UnitTests;

public sealed class ReconciliationTests
{
    [Fact]
    public void Parser_reads_csv_amount_as_exact_decimal()
    {
        var parser = new SettlementFileParser();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\nPLK-1,340.10,2026-12-17T10:00:00Z,Settled"));

        var row = Assert.Single(parser.Parse(stream, "settlement.csv", "AquaCo"));

        Assert.Equal("PLK-1", row.PaymentReference);
        Assert.Equal(340.10m, row.Amount);
        Assert.Equal("AquaCo", row.BillerCode);
    }

    [Fact]
    public async Task Ingest_flags_settlement_for_terminal_failed_payment_without_mutating_it()
    {
        var payments = new FakePayments(new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "PLK-2", 350m, 2.5m, 0m, DateTimeOffset.Parse("2026-12-17T10:00:00Z"), ReconciledPaymentStatus.Refunded));
        var service = CreateService(payments);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\nPLK-2,350.00,2026-12-17T10:00:00Z,Settled"));

        var report = await service.IngestAsync(stream, "settlement.csv", "AquaCo", new DateOnly(2026, 12, 17));

        Assert.Equal(ReconciliationDiscrepancyType.BillerSettledPayLinkFailed, Assert.Single(report.Discrepancies).Type);
        Assert.Empty(payments.Resolutions);
        Assert.Same(report, payments.Store.Saved);
    }

    [Fact]
    public async Task Matching_unknown_settlement_requests_payment_owner_resolution()
    {
        var payment = new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "PLK-3", 12.25m, 2.50m, 1m, DateTimeOffset.Parse("2026-12-16T10:00:00Z"), ReconciledPaymentStatus.Unknown) { RetryCount = 3 };
        var gateway = new FakePayments(payment);
        var service = CreateService(gateway);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\nPLK-3,12.25,2026-12-17T10:00:00Z,Settled"));

        var report = await service.IngestAsync(stream, "settlement.csv", "AquaCo", new DateOnly(2026, 12, 17));

        Assert.Equal(1, report.MatchedCount);
        Assert.Contains(payment.PaymentReference, gateway.Resolutions);
    }

    [Fact]
    public async Task Settlement_matches_reference_even_when_payment_was_created_on_previous_day()
    {
        var payment = new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "PLK-OLD", 12.25m, 2.50m, 1m, DateTimeOffset.Parse("2026-12-16T10:00:00Z"), ReconciledPaymentStatus.Unknown) { RetryCount = 3 };
        var gateway = new FakePayments(payment);
        var service = CreateService(gateway);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\nPLK-OLD,12.25,2026-12-17T10:00:00Z,Settled"));

        var report = await service.IngestAsync(stream, "settlement.csv", "AquaCo", new DateOnly(2026, 12, 17));

        Assert.Equal(1, report.MatchedCount);
        Assert.Contains(payment.PaymentReference, gateway.Resolutions);
    }

    [Fact]
    public async Task Unknown_payment_is_failed_when_complete_file_confirms_it_is_absent()
    {
        var payment = new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "PLK-MISSING", 12.25m, 2.50m, 1m, DateTimeOffset.Parse("2026-12-17T10:00:00Z"), ReconciledPaymentStatus.Unknown) { RetryCount = 3 };
        var gateway = new FakePayments(payment);
        var service = CreateService(gateway);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\n"));

        var report = await service.IngestAsync(stream, "settlement.csv", "AquaCo", new DateOnly(2026, 12, 17), isCompleteSettlementFile: true);

        Assert.Contains(ReconciliationDiscrepancyType.UnknownPaymentMissingInBiller, report.Discrepancies.Select(x => x.Type));
        Assert.Contains(payment.PaymentReference, gateway.Resolutions);
    }

    [Fact]
    public async Task Failed_row_resolves_matching_unknown_via_payment_owner_contract()
    {
        var payment = new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "PLK-DECLINED", 12.25m, 2.50m, 1m, DateTimeOffset.Parse("2026-12-17T10:00:00Z"), ReconciledPaymentStatus.Unknown) { RetryCount = 3 };
        var gateway = new FakePayments(payment);
        var service = CreateService(gateway);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\nPLK-DECLINED,12.25,2026-12-17T10:00:00Z,Failed"));

        var report = await service.IngestAsync(stream, "settlement.csv", "AquaCo", new DateOnly(2026, 12, 17));

        Assert.Equal(1, report.MatchedCount);
        Assert.Contains(payment.PaymentReference, gateway.Resolutions);
    }

    [Fact]
    public async Task Unknown_payment_is_not_resolved_before_three_status_requeries()
    {
        var payment = new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "PLK-RETRYING", 12.25m, 2.50m, 1m, DateTimeOffset.Parse("2026-12-17T10:00:00Z"), ReconciledPaymentStatus.Unknown) { RetryCount = 2 };
        var gateway = new FakePayments(payment);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\nPLK-RETRYING,12.25,2026-12-17T10:00:00Z,Settled"));

        var report = await CreateService(gateway).IngestAsync(stream, "settlement.csv", "AquaCo", new DateOnly(2026, 12, 17));

        Assert.Empty(gateway.Resolutions);
        Assert.Contains(ReconciliationDiscrepancyType.UnknownPaymentAwaitingRetries, report.Discrepancies.Select(x => x.Type));
    }

    [Fact]
    public async Task Daily_totals_sum_completed_amount_fees_commission_and_failures()
    {
        var gateway = new FakePayments(
            new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "A", 100.10m, 2.50m, 1m, DateTimeOffset.Parse("2026-12-17T10:00:00Z"), ReconciledPaymentStatus.Completed),
            new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "B", 49.90m, 1m, 0.4m, DateTimeOffset.Parse("2026-12-17T10:01:00Z"), ReconciledPaymentStatus.Completed),
            new PaymentSnapshot(Guid.NewGuid(), "AquaCo", "C", 20m, 0m, 0m, DateTimeOffset.Parse("2026-12-17T10:02:00Z"), ReconciledPaymentStatus.Failed));

        var result = await CreateService(gateway).GetDailyTotalsAsync(new DateOnly(2026, 12, 17), "AquaCo");
        var totals = Assert.Single(result.Billers);

        Assert.Equal(2, totals.CompletedPaymentCount);
        Assert.Equal(150m, totals.BillVolume);
        Assert.Equal(3.50m, totals.ServiceFees);
        Assert.Equal(1.40m, totals.AgentCommissions);
        Assert.Equal(1, totals.FailedOrRejectedCount);
    }

    [Fact]
    public async Task Empty_daily_totals_return_zero_values_for_requested_biller()
    {
        var result = await CreateService(new FakePayments()).GetDailyTotalsAsync(new DateOnly(2026, 12, 17), "AquaCo");

        var totals = Assert.Single(result.Billers);
        Assert.Equal(0, totals.CompletedPaymentCount);
        Assert.Equal(0m, totals.BillVolume);
        Assert.Equal(0m, totals.ServiceFees);
        Assert.Equal(0m, totals.AgentCommissions);
        Assert.Equal(0, totals.FailedOrRejectedCount);
    }

    [Fact]
    public void Parser_supports_json_settlement_arrays()
    {
        var parser = new SettlementFileParser();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("[{\"reference\":\"PLK-4\",\"amount\":\"25.05\",\"settledAt\":\"2026-12-17T10:00:00Z\",\"status\":\"success\"}]"));

        var row = Assert.Single(parser.Parse(stream, "settlement.json", "ElectroCo"));

        Assert.Equal(25.05m, row.Amount);
        Assert.Equal("PLK-4", row.PaymentReference);
    }

    private static ReconciliationService CreateService(FakePayments payments) => new(new SettlementFileParser(), payments, payments.Store, TimeProvider.System);

    private sealed class FakePayments(params PaymentSnapshot[] snapshots) : IReconciliationPaymentGateway
    {
        public FakeStore Store { get; } = new();
        public List<string> Resolutions { get; } = [];
        public Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsAsync(string? billerCode, DateOnly businessDate, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<PaymentSnapshot>>(snapshots.Where(x =>
                (billerCode is null || x.BillerCode == billerCode) &&
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(x.OccurredAtUtc, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")).DateTime) == businessDate).ToArray());
        public Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsByReferencesAsync(IReadOnlyCollection<string> references, string billerCode, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<PaymentSnapshot>>(snapshots.Where(x => x.BillerCode == billerCode && references.Contains(x.PaymentReference, StringComparer.OrdinalIgnoreCase)).ToArray());
        public Task ResolveUnknownAsCompletedAsync(string paymentReference, CancellationToken cancellationToken = default) { Resolutions.Add(paymentReference); return Task.CompletedTask; }
        public Task ResolveUnknownAsFailedAsync(string paymentReference, string reason, CancellationToken cancellationToken = default) { Resolutions.Add(paymentReference); return Task.CompletedTask; }
    }

    private sealed class FakeStore : IReconciliationStore
    {
        public ReconciliationReport? Saved { get; private set; }
        public Task SaveReportAsync(ReconciliationReport report, CancellationToken cancellationToken = default) { Saved = report; return Task.CompletedTask; }
        public Task<IReadOnlyList<ReconciliationReport>> GetReportsAsync(DateOnly businessDate, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ReconciliationReport>>(Saved is { } saved && saved.BusinessDate == businessDate ? [saved] : []);
    }
}
