using System.Collections.Concurrent;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Application.DTOs;
using PayLink.Modules.BillerCatalog.Application.Services;
using PayLink.Modules.BillerCatalog.Domain.Entities;
using PayLink.Modules.Reconciliation.Application;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;
using PayLink.Modules.Reconciliation.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class AuditLogTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 18, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Create_validates_required_fields_and_normalizes_role_amount_and_utc_timestamp()
    {
        var localTime = new DateTimeOffset(2026, 12, 18, 12, 30, 0, TimeSpan.FromHours(2));
        var actorId = Guid.NewGuid();

        var log = AuditLog.Create(
            actorId,
            "  ",
            "WalletHoldPlaced",
            "Reserve payment funds",
            "Wallet",
            "WALLET-1",
            localTime,
            amount: 12.345m,
            oldValues: "Active",
            newValues: "{\"amount\":12.35}",
            ipAddress: "127.0.0.1");

        Assert.NotEqual(Guid.Empty, log.AuditLogId);
        Assert.Equal(actorId, log.ActorAccountId);
        Assert.Equal("SYSTEM", log.ActorRole);
        Assert.Equal(12.35m, log.Amount);
        Assert.Equal(new DateTime(2026, 12, 18, 10, 30, 0, DateTimeKind.Utc), log.OccurredAtUtc);
        Assert.Equal(DateTimeKind.Utc, log.OccurredAtUtc.Kind);

        Assert.Throws<ArgumentException>(() => AuditLog.Create(null, "Admin", "", "Reason", "Biller", "B1", NowUtc));
        Assert.Throws<ArgumentException>(() => AuditLog.Create(null, "Admin", "Act", " ", "Biller", "B1", NowUtc));
        Assert.Throws<ArgumentException>(() => AuditLog.Create(null, "Admin", "Act", "Reason", "", "B1", NowUtc));
        Assert.Throws<ArgumentException>(() => AuditLog.Create(null, "Admin", "Act", "Reason", "Biller", "", NowUtc));
    }

    [Fact]
    public async Task Service_extracts_reason_and_amount_from_legacy_eight_arg_entries_and_clamps_queries()
    {
        var store = new InMemoryAuditLogStore();
        var service = new AuditLogService(store);
        var actorId = Guid.NewGuid();

        await service.LogAsync(new AuditEntry(
            actorId,
            "Customer",
            "RefundRequestSubmitted",
            "RefundRequest",
            "REQ-1",
            null,
            "{\"paymentReference\":\"PLK-1\",\"amount\":82.50,\"reason\":\"Duplicate charge\"}",
            NowUtc));

        var saved = Assert.Single(store.Entries);
        Assert.Equal("Duplicate charge", saved.Reason);
        Assert.Equal(82.50m, saved.Amount);

        var page = await service.QueryAsync(new AuditLogQuery(EntityType: " RefundRequest ", Page: 0, PageSize: 500));
        Assert.Equal(1, page.Page);
        Assert.Equal(200, page.PageSize);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal("REQ-1", Assert.Single(page.Items).EntityReference);
    }

    [Fact]
    public async Task DbContext_enforces_append_only_immutability_for_updates_and_deletes()
    {
        using var context = CreateReconciliationContext();

        var existing = AuditLog.Create(
            Guid.NewGuid(),
            "Admin",
            "BillerCreated",
            "Created ElectroCo",
            "Biller",
            "ElectroCo",
            NowUtc);

        context.Attach(existing);
        context.Entry(existing).State = EntityState.Modified;
        Assert.Throws<InvalidOperationException>(() => context.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());

        context.Entry(existing).State = EntityState.Deleted;
        Assert.Throws<InvalidOperationException>(() => context.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public void DbContext_maps_audit_logs_table_columns_indexes_and_migration()
    {
        using var context = CreateReconciliationContext();
        var entity = context.Model.FindEntityType(typeof(AuditLog));

        Assert.NotNull(entity);
        Assert.Equal("AuditLogs", entity.GetTableName());
        Assert.Equal("decimal(18,2)", entity.FindProperty(nameof(AuditLog.Amount))!.GetColumnType());
        Assert.Equal("datetime2", entity.FindProperty(nameof(AuditLog.OccurredAtUtc))!.GetColumnType());
        Assert.Equal("OccurredAt", entity.FindProperty(nameof(AuditLog.OccurredAtUtc))!.GetColumnName());
        Assert.Contains(entity.GetIndexes(), ix => ix.GetDatabaseName() == "IX_AuditLogs_OccurredAt");
        Assert.Contains(entity.GetIndexes(), ix => ix.GetDatabaseName() == "IX_AuditLogs_Entity");
        Assert.Contains(context.Database.GetMigrations(), m => m == "20261218000000_AddAuditLogs");
    }

    [Fact]
    public void Reconciliation_persistence_registers_audit_logger_and_query_service()
    {
        var services = new ServiceCollection();
        services.AddReconciliationPersistence("Server=localhost;Database=PayLinkTests;Trusted_Connection=True");
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var logger = scope.ServiceProvider.GetRequiredService<IAuditLogger>();
        var auditService = scope.ServiceProvider.GetRequiredService<AuditLogService>();

        Assert.IsType<AuditLogService>(logger);
        Assert.Same(logger, auditService);
    }

    [Fact]
    public async Task WalletOperationsService_audits_money_movements_without_duplicating_idempotent_replays()
    {
        var repo = new InMemoryWalletRepo();
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var agentAccountId = Guid.NewGuid();
        var agentWalletId = Guid.NewGuid();
        repo.SeedWallet(accountId, walletId, 500.00m);
        repo.SeedWallet(agentAccountId, agentWalletId, 100.00m);

        var auditStore = new InMemoryAuditLogStore();
        var auditService = new AuditLogService(auditStore);
        var sut = new WalletOperationsService(repo, new FixedClock(NowUtc), auditService);

        var paymentId = Guid.NewGuid();
        var hold = await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, paymentId, 102.50m));
        Assert.True(hold.Succeeded);

        // Idempotent replay of active hold must not emit a duplicate audit record.
        var replayHold = await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, paymentId, 102.50m));
        Assert.True(replayHold.Succeeded);

        var capture = await sut.CaptureHoldAsync(paymentId, 2.50m, agentAccountId, 1.00m);
        Assert.True(capture.Succeeded);

        var payment2 = Guid.NewGuid();
        await sut.PlaceHoldAsync(new WalletHoldRequest(accountId, payment2, 50.00m));
        var release = await sut.ReleaseHoldAsync(payment2);
        Assert.True(release.Succeeded);

        var refund = await sut.CreditRefundAsync(new WalletRefundRequest(Guid.NewGuid(), accountId, 25.00m, "Approved support refund"));
        Assert.True(refund.Succeeded);

        Assert.Equal(
            ["WalletHoldPlaced", "WalletHoldCaptured", "AgentCommissionCredited", "WalletHoldPlaced", "WalletHoldReleased", "WalletRefundCredited"],
            auditStore.Entries.Select(x => x.Action).ToArray());
        Assert.Equal(102.50m, auditStore.Entries[0].Amount);
        Assert.Equal(1.00m, auditStore.Entries[2].Amount);
        Assert.Equal(25.00m, auditStore.Entries[5].Amount);
        Assert.Equal("Approved support refund", auditStore.Entries[5].Reason);
    }

    [Fact]
    public async Task BillerCatalogAdministrationService_audits_biller_mutations_with_old_and_new_values()
    {
        var repo = new InMemoryBillerRepo();
        var auditStore = new InMemoryAuditLogStore();
        var auditService = new AuditLogService(auditStore);
        var sut = new BillerCatalogAdministrationService(repo, auditService);
        var adminId = Guid.NewGuid();

        var created = await sut.CreateBillerAsync(
            new CreateBillerCommand("ELECTRO", "ElectroCo", BillerCategory.Electricity, BillerProtocol.RestJson, "Sync", "electro"),
            actorAccountId: adminId);

        await sut.UpdateBillerAsync(
            created.BillerId,
            new UpdateBillerCommand("ElectroCo Updated", BillerCategory.Electricity, BillerProtocol.RestJson, "Sync", "electro-v2"),
            actorAccountId: adminId);

        await sut.SetBillerEnabledAsync(created.BillerId, false, actorAccountId: adminId);

        Assert.Equal(3, auditStore.Entries.Count);
        Assert.Equal("BillerCreated", auditStore.Entries[0].Action);
        Assert.Equal(adminId, auditStore.Entries[0].ActorAccountId);
        Assert.Null(auditStore.Entries[0].OldValues);
        Assert.Contains("ElectroCo", auditStore.Entries[0].NewValues);

        Assert.Equal("BillerUpdated", auditStore.Entries[1].Action);
        Assert.Contains("\"ElectroCo\"", auditStore.Entries[1].OldValues);
        Assert.Contains("ElectroCo Updated", auditStore.Entries[1].NewValues);

        Assert.Equal("BillerDisabled", auditStore.Entries[2].Action);
        Assert.Contains("Active", auditStore.Entries[2].OldValues);
        Assert.Contains("Disabled", auditStore.Entries[2].NewValues);
    }

    [Fact]
    public async Task ReconciliationService_audits_report_generation()
    {
        var auditStore = new InMemoryAuditLogStore();
        var auditService = new AuditLogService(auditStore);
        var payments = new StubReconciliationPayments();
        var service = new ReconciliationService(new SettlementFileParser(), payments, payments.Store, TimeProvider.System, auditService);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("reference,amount,settledAt,status\n"));

        var report = await service.IngestAsync(stream, "empty.csv", "AquaCo", new DateOnly(2026, 12, 18));

        var entry = Assert.Single(auditStore.Entries);
        Assert.Equal("ReconciliationReportGenerated", entry.Action);
        Assert.Equal("ReconciliationReport", entry.EntityType);
        Assert.Equal(report.ReportId.ToString(), entry.EntityReference);
        Assert.Contains("AquaCo", entry.Reason);
    }

    private static ReconciliationDbContext CreateReconciliationContext()
    {
        var options = new DbContextOptionsBuilder<ReconciliationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;
        return new ReconciliationDbContext(options);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class InMemoryAuditLogStore : IAuditLogStore
    {
        public List<AuditLog> Entries { get; } = [];

        public Task AddAsync(AuditLog entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }

        public Task<AuditLogPage> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
        {
            IEnumerable<AuditLog> filtered = Entries;
            if (!string.IsNullOrWhiteSpace(query.EntityType))
            {
                filtered = filtered.Where(x => x.EntityType == query.EntityType);
            }

            if (!string.IsNullOrWhiteSpace(query.EntityReference))
            {
                filtered = filtered.Where(x => x.EntityReference == query.EntityReference);
            }

            var list = filtered
                .OrderByDescending(x => x.OccurredAtUtc)
                .Select(x => new AuditLogItemDto(
                    x.AuditLogId,
                    x.ActorAccountId,
                    x.ActorRole,
                    x.Action,
                    x.Reason,
                    x.EntityType,
                    x.EntityReference,
                    x.Amount,
                    x.OldValues,
                    x.NewValues,
                    x.IpAddress,
                    new DateTimeOffset(x.OccurredAtUtc, TimeSpan.Zero)))
                .ToArray();

            var paged = list.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();
            return Task.FromResult(new AuditLogPage(paged, query.Page, query.PageSize, list.Length));
        }
    }

    private sealed class InMemoryWalletRepo : IAccountsWalletRepository
    {
        private readonly Dictionary<Guid, Wallet> _walletsByAccount = [];
        private readonly List<WalletHold> _holds = [];
        private readonly List<LedgerEntry> _ledger = [];

        public void SeedWallet(Guid accountId, Guid walletId, decimal initialBalance)
        {
            var wallet = new Wallet(walletId, accountId, NowUtc.UtcDateTime);
            _walletsByAccount[accountId] = wallet;
            _ledger.Add(new LedgerEntry(
                Guid.NewGuid(),
                walletId,
                LedgerEntryType.CardTopUp,
                LedgerDirection.Credit,
                initialBalance,
                $"SEED-{walletId:N}",
                NowUtc.UtcDateTime,
                "EGP",
                "Initial balance"));
        }

        public Task<Account?> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default) => Task.FromResult<Account?>(null);
        public Task<Account?> GetAccountByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult<Account?>(null);
        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<Wallet?> GetWalletByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default) => Task.FromResult(_walletsByAccount.GetValueOrDefault(accountId));
        public Task<WalletHold?> GetHoldByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.FromResult(_holds.FirstOrDefault(x => x.PaymentId == paymentId));
        public Task<LedgerEntry?> GetLedgerEntryByReferenceAsync(string reference, CancellationToken cancellationToken = default) => Task.FromResult(_ledger.FirstOrDefault(x => x.Reference == reference));

        public Task<WalletBalances> GetLedgerBalancesAsync(Guid walletId, CancellationToken cancellationToken = default)
        {
            var entries = _ledger.Where(x => x.WalletId == walletId).ToArray();
            var credits = entries.Where(x => x.Direction == LedgerDirection.Credit).Sum(x => x.Amount);
            var debits = entries.Where(x => x.Direction == LedgerDirection.Debit).Sum(x => x.Amount);
            var held = _holds.Where(x => x.WalletId == walletId && x.Status == WalletHoldStatus.Active).Sum(x => x.Amount);
            return Task.FromResult(new WalletBalances(credits - debits, held));
        }

        public Task<(IReadOnlyList<LedgerEntry> Items, int TotalCount)> GetLedgerPageAsync(Guid walletId, int page, int pageSize, CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<LedgerEntry>, int)>(([], 0));
        public Task AddAccountAsync(Account account, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddAgentProfileAsync(AgentProfile profile, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddWalletAsync(Wallet wallet, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddHoldAsync(WalletHold hold, CancellationToken cancellationToken = default) { _holds.Add(hold); return Task.CompletedTask; }
        public Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default) { _ledger.Add(entry); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<TResult> ExecuteInLockedWalletTransactionAsync<TResult>(Guid walletId, Func<CancellationToken, Task<TResult>> action, CancellationToken cancellationToken = default)
            => action(cancellationToken);
    }

    private sealed class InMemoryBillerRepo : IBillerCatalogRepository
    {
        private readonly List<Biller> _billers = [];
        private readonly List<BillerService> _services = [];

        public Task<IReadOnlyList<Biller>> GetBillersAsync(bool activeOnly, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Biller>>(_billers.ToArray());
        public Task<IReadOnlyList<BillerService>> GetServicesAsync(string billerCode, bool activeOnly, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<BillerService>>(_services.ToArray());
        public Task<Biller?> GetBillerAsync(Guid billerId, CancellationToken cancellationToken = default)
            => Task.FromResult(_billers.FirstOrDefault(x => x.BillerId == billerId));
        public Task<BillerService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken = default)
            => Task.FromResult(_services.FirstOrDefault(x => x.BillerServiceId == serviceId));
        public Task<BillerService?> GetServiceAsync(string billerCode, string serviceCode, bool activeOnly, CancellationToken cancellationToken = default)
            => Task.FromResult<BillerService?>(null);
        public Task AddBillerAsync(Biller biller, CancellationToken cancellationToken = default) { _billers.Add(biller); return Task.CompletedTask; }
        public Task AddServiceAsync(BillerService billerService, CancellationToken cancellationToken = default) { _services.Add(billerService); return Task.CompletedTask; }
        public Task AddRequiredFieldsAsync(IEnumerable<BillerRequiredField> fields, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void RemoveBiller(Biller biller) => _billers.Remove(biller);
        public void RemoveService(BillerService billerService) => _services.Remove(billerService);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubReconciliationPayments : IReconciliationPaymentGateway
    {
        public StubStore Store { get; } = new();
        public Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsAsync(string? billerCode, DateOnly businessDate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PaymentSnapshot>>([]);
        public Task<IReadOnlyList<PaymentSnapshot>> GetPaymentsByReferencesAsync(IReadOnlyCollection<string> references, string billerCode, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PaymentSnapshot>>([]);
        public Task ResolveUnknownAsCompletedAsync(string paymentReference, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ResolveUnknownAsFailedAsync(string paymentReference, string reason, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubStore : IReconciliationStore
    {
        public Task SaveReportAsync(ReconciliationReport report, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<ReconciliationReport>> GetReportsAsync(DateOnly businessDate, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ReconciliationReport>>([]);
    }
}
