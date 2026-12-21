using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Api.Endpoints;
using PayLink.Api.Integrations;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.BuildingBlocks.Infrastructure.Events;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Application.Services;
using PayLink.Modules.AccountsWallet.Domain.Entities;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Application.DTOs;
using PayLink.Modules.BillerIntegration.Application.Services;
using PayLink.Modules.BillerIntegration.Domain.Entities;
using PayLink.Modules.BillerIntegration.Infrastructure.Adapters;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Application.Services;
using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Enums;
using PayLink.Modules.Notifications.Application.Delivery;
using PayLink.Modules.Notifications.Application.Events;
using PayLink.Modules.Notifications.Application.Templates;
using PayLink.Modules.Notifications.Domain.Entities;
using PayLink.Modules.Notifications.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.Reconciliation.Application;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;
using Xunit;

namespace PayLink.IntegrationTests;

/// <summary>
/// End-to-end cross-module integration tests covering Hard Cases HC-2, HC-3, HC-4, HC-6, HC-7, and HC-8
/// (complementing HC-1 in <see cref="IdempotencyHardCaseTests"/> and HC-5 in <see cref="HardCase5NotificationTests"/>).
/// </summary>
public sealed class AllHardCasesIntegrationTests
{
    private static readonly DateTimeOffset BaseUtc = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HC2_biller_timeout_marks_unknown_keeps_funds_held_schedules_three_retries_and_resolves_on_requery()
    {
        var clock = new MutableClock(BaseUtc);
        var walletRepo = new InMemoryWalletRepo();
        var accountId = SeedCustomerWallet(walletRepo, 500.00m, clock.UtcNow);
        var billerRepo = new InMemoryBillerIntegrationRepo();
        var paymentRepo = new InMemoryPaymentRepo();
        var adapter = new TimeoutThenCompletedAdapter("ELECTROCO");

        var harness = CreateHarness(clock, walletRepo, billerRepo, paymentRepo, [adapter]);

        // 1. ElectroCo hangs beyond PayLink's 10s timeout budget (simulating 12s delay).
        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 250.00m, new Dictionary<string, string> { ["meterNumber"] = "MTR-100045" }),
            accountId,
            "Customer",
            "hc2-timeout-key-1");

        Assert.Equal(202, result.HttpStatusCode);
        Assert.NotNull(result.Payment);
        Assert.Equal("Unknown", result.Payment!.State);

        // Funds MUST stay held (250.00 + 2.50 fee = 252.50); NEVER auto-refund from Unknown.
        var balancesAfterTimeout = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(247.50m, balancesAfterTimeout.AvailableBalance);
        Assert.Equal(252.50m, balancesAfterTimeout.HeldBalance);

        // BillerIntegration scheduled exactly 3 status re-queries at +1m, +5m, +15m.
        var billerTx = Assert.Single(billerRepo.Transactions);
        Assert.Equal(BillerTransactionStatus.Unknown, billerTx.Status);
        Assert.Equal([1, 2, 3], billerTx.RetrySchedules.Select(s => s.AttemptNumber).ToArray());
        Assert.Equal(
            [1d, 5d, 15d],
            billerTx.RetrySchedules.Select(s => (s.ScheduledAtUtc - BaseUtc.UtcDateTime).TotalMinutes).ToArray());

        // 2. Advance clock +1 minute so retry #1 executes; ElectroCo confirms payment succeeded.
        clock.Advance(TimeSpan.FromMinutes(1));
        var retryService = new BillerRetryService(billerRepo, harness.Gateway, clock);
        var retryResults = await retryService.ExecuteDueAsync();

        var firstRetry = Assert.Single(retryResults);
        Assert.Equal(1, firstRetry.AttemptNumber);
        Assert.Equal(BillerPaymentStatus.Completed, firstRetry.Outcome);

        var resolved = await harness.Orchestrator.ResolveAsyncOutcomeAsync(
            firstRetry.PaymentReference,
            firstRetry.Outcome,
            firstRetry.BillerReference,
            firstRetry.Reason,
            "BillerStatusRetry");

        Assert.Equal("Completed", resolved.State);
        var finalBalances = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(247.50m, finalBalances.AvailableBalance);
        Assert.Equal(0.00m, finalBalances.HeldBalance);
    }

    [Fact]
    public async Task HC3_aquaco_soap_refusal_transitions_failed_to_refunded_releases_hold_and_notifies_customer()
    {
        var clock = new MutableClock(BaseUtc);
        var walletRepo = new InMemoryWalletRepo();
        var accountId = SeedCustomerWallet(walletRepo, 500.00m, clock.UtcNow);
        var billerRepo = new InMemoryBillerIntegrationRepo();
        var paymentRepo = new InMemoryPaymentRepo();
        var notificationRepo = new InMemoryNotificationRepo();

        const string soapRefusal =
            "<soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>" +
            "<PayResponse><Status>rejected</Status><Reference>AQ-REF-9</Reference><Message>Overpayment refused</Message></PayResponse>" +
            "</soap:Body></soap:Envelope>";
        using var aquaHttp = new HttpClient(new StaticHttpHandler(HttpStatusCode.OK, soapRefusal, "text/xml"))
        {
            BaseAddress = new Uri("https://aquaco.test")
        };
        var aquaAdapter = new AquaCoAdapter(aquaHttp);

        var harness = CreateHarness(clock, walletRepo, billerRepo, paymentRepo, [aquaAdapter], notificationRepo);

        var result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("AQUACO", "WATER-BILL", 180.00m, new Dictionary<string, string> { ["accountNumber"] = "AQUA-200045" }),
            accountId,
            "Customer",
            "hc3-aquaco-refusal-key");

        Assert.Equal(422, result.HttpStatusCode);
        Assert.Equal("BILLER_REFUSED", result.ErrorCode);
        Assert.NotNull(result.Payment);
        Assert.Equal("Refunded", result.Payment!.State);

        // Hold MUST be completely released back to available balance.
        var balances = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(500.00m, balances.AvailableBalance);
        Assert.Equal(0.00m, balances.HeldBalance);

        // State history MUST preserve exact Failed -> Refunded audit trail.
        var storedPayment = Assert.Single(paymentRepo.Payments);
        Assert.Contains(storedPayment.StateHistory, h => h.NewState == PayLink.Modules.PaymentProcessing.Domain.Enums.PaymentState.Failed);
        Assert.Contains(storedPayment.StateHistory, h => h.NewState == PayLink.Modules.PaymentProcessing.Domain.Enums.PaymentState.Refunded);

        // Failure/refund notification MUST be dispatched via Observer to SMS & Push channels.
        Assert.Equal(2, notificationRepo.Items.Count);
        Assert.All(notificationRepo.Items, n => Assert.Equal(NotificationStatus.Delivered, n.Status));
    }

    [Fact]
    public async Task HC4_concurrent_payments_exceeding_wallet_balance_complete_one_and_reject_second_never_negative()
    {
        var clock = new MutableClock(BaseUtc);
        var walletRepo = new InMemoryWalletRepo();
        var accountId = SeedCustomerWallet(walletRepo, 400.00m, clock.UtcNow);
        var billerRepo = new InMemoryBillerIntegrationRepo();
        var paymentRepo = new InMemoryPaymentRepo();
        var countingAdapter = new CountingElectroCoAdapter();

        var harness = CreateHarness(clock, walletRepo, billerRepo, paymentRepo, [countingAdapter]);

        var barrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var payment1 = Task.Run(async () =>
        {
            await barrier.Task;
            return await harness.Orchestrator.PayBillAsync(
                new PayBillCommand("ELECTROCO", "ELEC-BILL", 300.00m, new Dictionary<string, string> { ["meterNumber"] = "MTR-100045" }),
                accountId,
                "Customer",
                "hc4-concurrent-key-A");
        });
        var payment2 = Task.Run(async () =>
        {
            await barrier.Task;
            return await harness.Orchestrator.PayBillAsync(
                new PayBillCommand("ELECTROCO", "ELEC-BILL", 300.00m, new Dictionary<string, string> { ["meterNumber"] = "MTR-100045" }),
                accountId,
                "Customer",
                "hc4-concurrent-key-B");
        });

        barrier.SetResult();
        var results = await Task.WhenAll(payment1, payment2);

        // Total per payment = 300.00 + 2.50 = 302.50 EGP; balance = 400.00 EGP -> exactly one can succeed.
        Assert.Equal(1, results.Count(r => r.HttpStatusCode == 200 && r.Payment?.State == "Completed"));
        Assert.Equal(1, results.Count(r => r.HttpStatusCode == 422 && r.ErrorCode == "INSUFFICIENT_FUNDS" && r.Payment?.State == "Rejected"));
        Assert.Equal(1, countingAdapter.PayCalls);

        var finalBalances = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(97.50m, finalBalances.AvailableBalance);
        Assert.Equal(0.00m, finalBalances.HeldBalance);
        Assert.True(finalBalances.AvailableBalance >= 0m);
    }

    [Fact]
    public async Task HC6_duplicate_topupnet_success_callbacks_complete_once_ignore_duplicates_and_audit_late_callbacks()
    {
        const string callbackSecret = "hc6-topupnet-secret";
        var clock = new MutableClock(BaseUtc);
        var walletRepo = new InMemoryWalletRepo();
        var accountId = SeedCustomerWallet(walletRepo, 300.00m, clock.UtcNow);
        var billerRepo = new InMemoryBillerIntegrationRepo();
        var paymentRepo = new InMemoryPaymentRepo();
        var auditLogger = new RecordingAuditLogger();

        using var topUpHttp = new HttpClient(new StaticHttpHandler(
            HttpStatusCode.Accepted,
            "{\"status\":\"accepted\",\"reference\":\"TOP-ACK-1\",\"message\":\"Accepted for async processing\"}",
            "application/json"))
        {
            BaseAddress = new Uri("https://topupnet.test")
        };
        var topUpAdapter = new TopUpNetAdapter(topUpHttp);
        var harness = CreateHarness(clock, walletRepo, billerRepo, paymentRepo, [topUpAdapter], auditLogger: auditLogger);

        // 1. Submit TopUpNet payment (100.00 EGP + 1.5% = 101.50 EGP total) -> stays SentToBiller (202 Accepted)
        var initial = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("TOPUPNET", "MOBILE-TOPUP", 100.00m, new Dictionary<string, string> { ["phoneNumber"] = "01012345678" }),
            accountId,
            "Customer",
            "hc6-topup-key-1");

        Assert.Equal(202, initial.HttpStatusCode);
        Assert.Equal("SentToBiller", initial.Payment!.State);
        Assert.True(initial.Payment.ExternalAckReceived);

        var paymentRef = initial.Payment.PaymentReference;
        var callbackService = new TopUpNetCallbackService(billerRepo, clock, new TopUpNetCallbackOptions { SigningSecret = callbackSecret });
        var rawPayload = $"{{\"paymentReference\":\"{paymentRef}\",\"status\":\"success\",\"providerReference\":\"TOP-FINAL-1\"}}";
        var validSignature = SignHex(callbackSecret, rawPayload);

        // 2. Tampered signature -> 401 Unauthorized, payment remains SentToBiller
        var invalidResult = await BillerCallbacksEndpoints.HandleTopUpNetAsync(
            new TopUpNetCallbackCommand(paymentRef, "cb-bad", "success", "TOP-FINAL-1", null, rawPayload, "0000"),
            callbackService,
            harness.Orchestrator,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsAssignableFrom<IStatusCodeHttpResult>(invalidResult).StatusCode);

        // 3. First valid callback -> 200 OK, transitions SentToBiller -> Completed, captures hold once
        var firstCallback = await BillerCallbacksEndpoints.HandleTopUpNetAsync(
            new TopUpNetCallbackCommand(paymentRef, "cb-1", "success", "TOP-FINAL-1", null, rawPayload, validSignature),
            callbackService,
            harness.Orchestrator,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsAssignableFrom<IStatusCodeHttpResult>(firstCallback).StatusCode);

        var afterFirst = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(198.50m, afterFirst.AvailableBalance);
        Assert.Equal(0.00m, afterFirst.HeldBalance);

        // 4. Exact duplicate callback (same callbackId) -> 200 OK, duplicate ignored, zero extra wallet capture
        var exactDuplicate = await BillerCallbacksEndpoints.HandleTopUpNetAsync(
            new TopUpNetCallbackCommand(paymentRef, "cb-1", "success", "TOP-FINAL-1", null, rawPayload, validSignature),
            callbackService,
            harness.Orchestrator,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsAssignableFrom<IStatusCodeHttpResult>(exactDuplicate).StatusCode);
        Assert.Single(billerRepo.Callbacks, c => c.ExternalCallbackId == "cb-1");

        // 5. Late duplicate callback with a new callbackId after terminal Completed -> ignored and audited
        var lateDuplicate = await BillerCallbacksEndpoints.HandleTopUpNetAsync(
            new TopUpNetCallbackCommand(paymentRef, "cb-2-late", "success", "TOP-FINAL-1", null, rawPayload, validSignature),
            callbackService,
            harness.Orchestrator,
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status200OK, Assert.IsAssignableFrom<IStatusCodeHttpResult>(lateDuplicate).StatusCode);

        var afterDuplicates = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(198.50m, afterDuplicates.AvailableBalance);
        Assert.Equal(0.00m, afterDuplicates.HeldBalance);
        Assert.Contains(auditLogger.Entries, e => e.Action == "DuplicateCallbackIgnored" && e.EntityId == paymentRef);
    }

    [Fact]
    public async Task HC7_reconciliation_flags_biller_settled_vs_paylink_failed_discrepancy_without_mutating_terminal_payment()
    {
        var clock = new MutableClock(BaseUtc);
        var walletRepo = new InMemoryWalletRepo();
        var accountId = SeedCustomerWallet(walletRepo, 500.00m, clock.UtcNow);
        var billerRepo = new InMemoryBillerIntegrationRepo();
        var paymentRepo = new InMemoryPaymentRepo();

        const string soapRefusal =
            "<soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>" +
            "<PayResponse><Status>failed</Status><Reference>AQ-FAIL-7</Reference><Message>Timeout mismatch</Message></PayResponse>" +
            "</soap:Body></soap:Envelope>";
        using var aquaHttp = new HttpClient(new StaticHttpHandler(HttpStatusCode.OK, soapRefusal, "text/xml"))
        {
            BaseAddress = new Uri("https://aquaco.test")
        };
        var harness = CreateHarness(clock, walletRepo, billerRepo, paymentRepo, [new AquaCoAdapter(aquaHttp)]);

        // 1. AquaCo reports failure -> PayLink transitions Failed -> Refunded and releases hold.
        var failedPayment = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("AQUACO", "WATER-BILL", 120.00m, new Dictionary<string, string> { ["accountNumber"] = "AQUA-200046" }),
            accountId,
            "Customer",
            "hc7-aquaco-key");
        Assert.Equal("Refunded", failedPayment.Payment!.State);
        var paymentRef = failedPayment.Payment.PaymentReference;

        // 2. Next morning AquaCo's settlement file claims the payment was Settled!
        var services = new ServiceCollection();
        services.AddSingleton(harness.Orchestrator);
        using var provider = services.BuildServiceProvider();

        var reconGateway = new PaymentProcessingReconciliationGateway(paymentRepo, provider);
        var reconStore = new InMemoryReconciliationStore();
        var reconService = new ReconciliationService(new SettlementFileParser(), reconGateway, reconStore, TimeProvider.System);

        var csv = $"reference,amount,settledAt,status\n{paymentRef},120.00,2026-12-19T10:05:00Z,Settled\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var report = await reconService.IngestAsync(stream, "aquaco-2026-12-19.csv", "AQUACO", new DateOnly(2026, 12, 19));

        var discrepancy = Assert.Single(report.Discrepancies);
        Assert.Equal(ReconciliationDiscrepancyType.BillerSettledPayLinkFailed, discrepancy.Type);
        Assert.Equal(paymentRef, discrepancy.PaymentReference);

        // Terminal payment state & customer wallet MUST NOT be silently mutated by reconciliation.
        var stored = await paymentRepo.GetByReferenceAsync(paymentRef);
        Assert.Equal(PayLink.Modules.PaymentProcessing.Domain.Enums.PaymentState.Refunded, stored!.State);
        var balances = await harness.Wallet.GetBalancesAsync(accountId);
        Assert.Equal(500.00m, balances.AvailableBalance);
        Assert.Equal(0.00m, balances.HeldBalance);
    }

    [Fact]
    public async Task HC8_swapping_electroco_v2_and_adding_fourth_biller_requires_only_adapter_with_zero_core_changes()
    {
        var clock = new MutableClock(BaseUtc);
        var walletRepo = new InMemoryWalletRepo();
        var accountId = SeedCustomerWallet(walletRepo, 1000.00m, clock.UtcNow);
        var billerRepo = new InMemoryBillerIntegrationRepo();
        var paymentRepo = new InMemoryPaymentRepo();

        // 1. Plug in ElectroCo v2 adapter (piasters + renamed fields + HMAC signature) AND a brand-new 4th biller (GasCo).
        var v2Recorder = new RecordingHttpHandler(HttpStatusCode.OK, "{\"status\":\"completed\",\"reference\":\"ECOV2-77\",\"message\":\"Paid via v2\"}");
        using var v2Http = new HttpClient(v2Recorder) { BaseAddress = new Uri("https://electroco-v2.test") };
        var electroV2Adapter = new ElectroCoV2Adapter(v2Http, "hc8-v2-hmac-secret");
        var gasCoAdapter = new GasCoFourthBillerAdapter();

        var harness = CreateHarness(clock, walletRepo, billerRepo, paymentRepo, [electroV2Adapter, gasCoAdapter]);

        // ElectroCo v2 payment succeeds end-to-end with zero changes to PaymentProcessing, FeesCommissions, FraudChecks, or AccountsWallet.
        var v2Result = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("ELECTROCO", "ELEC-BILL", 150.50m, new Dictionary<string, string> { ["meterNumber"] = "MTR-9988" }),
            accountId,
            "Customer",
            "hc8-electroco-v2-key");

        Assert.Equal(200, v2Result.HttpStatusCode);
        Assert.Equal("Completed", v2Result.Payment!.State);
        Assert.Equal("ECOV2-77", v2Result.Payment.BillerTransactionReference);
        Assert.Contains("\"amount_piasters\":15050", v2Recorder.LastBody);
        Assert.Contains("\"meter_id\":\"MTR-9988\"", v2Recorder.LastBody);
        Assert.True(v2Recorder.LastRequest!.Headers.Contains("X-ElectroCo-Signature"));

        // Brand-new 4th biller ("GASCO") succeeds through the exact same untouched PaymentOrchestratorService.
        var gasResult = await harness.Orchestrator.PayBillAsync(
            new PayBillCommand("GASCO", "GAS-BILL", 80.00m, new Dictionary<string, string> { ["gasAccount"] = "GAS-4455" }),
            accountId,
            "Customer",
            "hc8-gasco-new-biller-key");

        Assert.Equal(200, gasResult.HttpStatusCode);
        Assert.Equal("Completed", gasResult.Payment!.State);
        Assert.Equal("GAS-REF-1", gasResult.Payment.BillerTransactionReference);
    }

    private static TestHarness CreateHarness(
        MutableClock clock,
        InMemoryWalletRepo walletRepo,
        InMemoryBillerIntegrationRepo billerRepo,
        InMemoryPaymentRepo paymentRepo,
        IEnumerable<IBillerAdapter> adapters,
        InMemoryNotificationRepo? notificationRepo = null,
        RecordingAuditLogger? auditLogger = null)
    {
        var feeRepo = new InMemoryFeeRepo(clock.UtcNow);
        var fraudRepo = new InMemoryFraudRepo(clock.UtcNow);
        var feeCalculator = new FeeCalculatorService(feeRepo);
        var fraudAssessment = new FraudAssessmentService(fraudRepo);
        var wallet = new WalletOperationsService(walletRepo, clock, auditLogger);
        var gateway = new BillerGatewayService(adapters, billerRepo, clock);

        IIntegrationEventPublisher publisher;
        if (notificationRepo is not null)
        {
            var observer = new PaymentNotificationObserver(
                new NotificationDeliveryDispatcher(new AlwaysDeliveredProvider(), clock, notificationRepo),
                new NotificationTemplateRenderer(NotificationTemplates.Default),
                clock);
            publisher = new InProcessIntegrationEventPublisher([observer]);
        }
        else
        {
            publisher = new NoOpEventPublisher();
        }

        var orchestrator = new PaymentOrchestratorService(
            paymentRepo,
            new MultiBillerCatalog(),
            feeCalculator,
            fraudAssessment,
            wallet,
            gateway,
            publisher,
            clock,
            auditLogger);

        return new TestHarness(orchestrator, wallet, gateway);
    }

    private static Guid SeedCustomerWallet(InMemoryWalletRepo repo, decimal balance, DateTimeOffset nowUtc)
    {
        var accountId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        repo.Accounts.Add(new Account(accountId, "Integration User", $"user-{accountId:N}@paylink.local", null, "hash", AccountRole.Customer, nowUtc.UtcDateTime));
        repo.Wallets.Add(new Wallet(walletId, accountId, nowUtc.UtcDateTime));
        if (balance > 0m)
        {
            repo.LedgerEntries.Add(new LedgerEntry(
                Guid.NewGuid(),
                walletId,
                LedgerEntryType.CardTopUp,
                LedgerDirection.Credit,
                balance,
                $"SEED-{walletId:N}",
                nowUtc.UtcDateTime,
                "EGP",
                "Initial balance"));
        }

        return accountId;
    }

    private static string SignHex(string secret, string rawPayload) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(rawPayload))).ToLowerInvariant();

    private sealed record TestHarness(PaymentOrchestratorService Orchestrator, WalletOperationsService Wallet, BillerGatewayService Gateway);

    private sealed class MutableClock(DateTimeOffset initialUtc) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; private set; } = initialUtc;
        public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    }

    private sealed class TimeoutThenCompletedAdapter(string billerCode) : IBillerAdapter
    {
        public string BillerCode => billerCode;
        public Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new BillerInquiryResult(250.00m, "EGP", "Customer", "REF-1"));
        public Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
            => throw new TaskCanceledException("Simulated 12s biller timeout exceeding PayLink 10s client timeout.");
        public Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(BillerPaymentStatus.Completed);
    }

    private sealed class CountingElectroCoAdapter : IBillerAdapter
    {
        private int _payCalls;
        public int PayCalls => Volatile.Read(ref _payCalls);
        public string BillerCode => "ELECTROCO";
        public Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new BillerInquiryResult(300.00m, "EGP", "Customer", "REF-HC4"));
        public Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
        {
            var count = Interlocked.Increment(ref _payCalls);
            return Task.FromResult(new BillerPaymentResult(BillerPaymentStatus.Completed, $"ECO-HC4-{count}", "Paid"));
        }
        public Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(BillerPaymentStatus.Completed);
    }

    private sealed class GasCoFourthBillerAdapter : IBillerAdapter
    {
        public string BillerCode => "GASCO";
        public Task<BillerInquiryResult> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new BillerInquiryResult(80.00m, "EGP", "Gas Customer", "GAS-INV-1"));
        public Task<BillerPaymentResult> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new BillerPaymentResult(BillerPaymentStatus.Completed, "GAS-REF-1", "Gas bill paid"));
        public Task<BillerPaymentStatus> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(BillerPaymentStatus.Completed);
    }

    private sealed class StaticHttpHandler(HttpStatusCode statusCode, string body, string contentType) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, contentType)
            });
    }

    private sealed class RecordingHttpHandler(HttpStatusCode statusCode, string responseJson) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class MultiBillerCatalog : IBillerCatalog
    {
        public Task<BillerServiceDefinition?> GetActiveServiceAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default)
            => Task.FromResult<BillerServiceDefinition?>(new(billerCode, serviceCode, 5.00m, 10_000.00m, []));
        public Task<InputValidationResult> ValidateInputsAsync(string billerCode, string serviceCode, IReadOnlyDictionary<string, string> inputs, CancellationToken cancellationToken = default)
            => Task.FromResult(InputValidationResult.Valid());
    }

    private sealed class AlwaysDeliveredProvider : INotificationProvider
    {
        public Task<NotificationProviderResult> SendAsync(Notification notification, CancellationToken cancellationToken = default)
            => Task.FromResult(NotificationProviderResult.Success($"MOCK-{notification.Channel}"));
    }

    private sealed class NoOpEventPublisher : IIntegrationEventPublisher
    {
        public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default) where TEvent : IIntegrationEvent
            => Task.CompletedTask;
    }

    private sealed class RecordingAuditLogger : IAuditLogger
    {
        public ConcurrentBag<AuditEntry> Entries { get; } = [];
        public Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryNotificationRepo : INotificationRepository
    {
        public List<Notification> Items { get; } = [];
        public Task SaveAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            if (!Items.Contains(notification)) Items.Add(notification);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryReconciliationStore : IReconciliationStore
    {
        public List<ReconciliationReport> Reports { get; } = [];
        public Task SaveReportAsync(ReconciliationReport report, CancellationToken cancellationToken = default)
        {
            Reports.Add(report);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<ReconciliationReport>> GetReportsAsync(DateOnly businessDate, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ReconciliationReport>>(Reports.Where(r => r.BusinessDate == businessDate).ToList());
    }

    private sealed class InMemoryBillerIntegrationRepo : IBillerIntegrationRepository
    {
        public List<BillerTransaction> Transactions { get; } = [];
        public List<BillerCallbackLog> Callbacks { get; } = [];

        public Task<BillerTransaction?> GetTransactionAsync(string paymentReference, CancellationToken cancellationToken = default)
            => Task.FromResult(Transactions.FirstOrDefault(t => string.Equals(t.PaymentReference, paymentReference, StringComparison.OrdinalIgnoreCase)));
        public Task<BillerCallbackLog?> GetCallbackAsync(string billerCode, string paymentReference, string externalCallbackId, CancellationToken cancellationToken = default)
            => Task.FromResult(Callbacks.FirstOrDefault(c =>
                string.Equals(c.BillerCode, billerCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(c.PaymentReference, paymentReference, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(c.ExternalCallbackId, externalCallbackId, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<BillerRetrySchedule>> GetDueRetriesAsync(DateTime utcNow, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<BillerRetrySchedule>>(
                Transactions.SelectMany(t => t.RetrySchedules)
                    .Where(s => s.ExecutedAtUtc is null && s.ScheduledAtUtc <= utcNow)
                    .OrderBy(s => s.ScheduledAtUtc)
                    .ToList());
        public Task AddTransactionAsync(BillerTransaction transaction, CancellationToken cancellationToken = default)
        {
            lock (Transactions) Transactions.Add(transaction);
            return Task.CompletedTask;
        }
        public Task AddCallbackAsync(BillerCallbackLog callback, CancellationToken cancellationToken = default)
        {
            lock (Callbacks) Callbacks.Add(callback);
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryWalletRepo : IAccountsWalletRepository
    {
        private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();
        public List<Account> Accounts { get; } = [];
        public List<AgentProfile> AgentProfiles { get; } = [];
        public List<Wallet> Wallets { get; } = [];
        public List<WalletHold> Holds { get; } = [];
        public List<LedgerEntry> LedgerEntries { get; } = [];

        public Task<Account?> GetAccountByIdAsync(Guid accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.FirstOrDefault(a => a.AccountId == accountId));
        public Task<Account?> GetAccountByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.FirstOrDefault(a => string.Equals(a.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));
        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.Any(a => string.Equals(a.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)));
        public Task<bool> PhoneNumberExistsAsync(string phoneNumber, CancellationToken cancellationToken = default)
            => Task.FromResult(Accounts.Any(a => string.Equals(a.PhoneNumber, phoneNumber, StringComparison.Ordinal)));
        public Task AddAccountAsync(Account account, CancellationToken cancellationToken = default) { Accounts.Add(account); return Task.CompletedTask; }
        public Task AddAgentProfileAsync(AgentProfile profile, CancellationToken cancellationToken = default) { AgentProfiles.Add(profile); return Task.CompletedTask; }
        public Task<Wallet?> GetWalletByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(Wallets.FirstOrDefault(w => w.AccountId == accountId));
        public Task AddWalletAsync(Wallet wallet, CancellationToken cancellationToken = default) { Wallets.Add(wallet); return Task.CompletedTask; }
        public Task<WalletBalances> GetLedgerBalancesAsync(Guid walletId, CancellationToken cancellationToken = default)
        {
            var entries = LedgerEntries.Where(e => e.WalletId == walletId).ToList();
            var credits = entries.Where(e => e.Direction == LedgerDirection.Credit).Sum(e => e.Amount);
            var debits = entries.Where(e => e.Direction == LedgerDirection.Debit && e.EntryType != LedgerEntryType.PaymentCapture).Sum(e => e.Amount);
            var holds = entries.Where(e => e.EntryType == LedgerEntryType.PaymentHold).Sum(e => e.Amount);
            var captures = entries.Where(e => e.EntryType == LedgerEntryType.PaymentCapture).Sum(e => e.Amount);
            var releases = entries.Where(e => e.EntryType == LedgerEntryType.HoldRelease).Sum(e => e.Amount);
            return Task.FromResult(new WalletBalances(credits - debits, holds - captures - releases));
        }
        public Task<WalletHold?> GetHoldByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
            => Task.FromResult(Holds.FirstOrDefault(h => h.PaymentId == paymentId));
        public Task AddHoldAsync(WalletHold hold, CancellationToken cancellationToken = default) { Holds.Add(hold); return Task.CompletedTask; }
        public Task<LedgerEntry?> GetLedgerEntryByReferenceAsync(string reference, CancellationToken cancellationToken = default)
            => Task.FromResult(LedgerEntries.FirstOrDefault(e => e.Reference == reference));
        public Task AddLedgerEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default) { LedgerEntries.Add(entry); return Task.CompletedTask; }
        public Task<(IReadOnlyList<LedgerEntry> Items, int TotalCount)> GetLedgerPageAsync(Guid walletId, int page, int pageSize, CancellationToken cancellationToken = default)
            => Task.FromResult<(IReadOnlyList<LedgerEntry>, int)>(([], 0));
        public async Task<TResult> ExecuteInLockedWalletTransactionAsync<TResult>(Guid walletId, Func<CancellationToken, Task<TResult>> action, CancellationToken cancellationToken = default)
        {
            var gate = _locks.GetOrAdd(walletId, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(cancellationToken);
            try { return await action(cancellationToken); }
            finally { gate.Release(); }
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryFeeRepo(DateTimeOffset nowUtc) : IFeeRuleRepository
    {
        private readonly List<FeeRule> _rules =
        [
            .. DefaultFeeSchedule.CreateDefaultRules(nowUtc.AddDays(-1)),
            FeeRule.CreateFixed("GASCO", "GasCo Fixed Fee", 2.00m, nowUtc.AddDays(-1))
        ];
        private decimal _rate = Commission.DefaultAgentCommissionRate;

        public Task<FeeRule?> GetActiveRuleAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_rules.LastOrDefault(r => string.Equals(r.BillerCode, billerCode, StringComparison.OrdinalIgnoreCase) && r.IsEffectiveAt(atUtc)));
        public Task<IReadOnlyList<FeeRule>> GetAllRulesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<FeeRule>>(_rules);
        public Task SaveRuleAsync(FeeRule rule, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Promotion?> GetActivePromotionForBillerAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default) => Task.FromResult<Promotion?>(null);
        public Task<IReadOnlyList<Promotion>> GetAllPromotionsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Promotion>>([]);
        public Task SavePromotionAsync(Promotion promotion, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<decimal> GetAgentCommissionRateAsync(CancellationToken cancellationToken = default) => Task.FromResult(_rate);
        public Task SaveAgentCommissionRateAsync(decimal commissionRate, CancellationToken cancellationToken = default) { _rate = commissionRate; return Task.CompletedTask; }
    }

    private sealed class InMemoryFraudRepo(DateTimeOffset nowUtc) : IFraudRepository
    {
        private readonly FraudConfiguration _config = FraudConfiguration.CreateDefault(nowUtc);
        private readonly ConcurrentDictionary<Guid, AccountBlockState> _states = new();
        private readonly ConcurrentBag<FraudPaymentAttempt> _attempts = [];

        public Task<FraudConfiguration> GetOrCreateConfigurationAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.FromResult(_config);
        public Task SaveConfigurationAsync(FraudConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<AccountBlockState> GetOrCreateAccountStateAsync(Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_states.GetOrAdd(accountId, id => new AccountBlockState(id, nowUtc)));
        public Task SaveAccountStateAsync(AccountBlockState state, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<decimal> GetDailyActiveBillTotalAsync(Guid accountId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_attempts.Where(a => a.AccountId == accountId && a.Status == FraudAttemptStatus.Active && a.AttemptedAtUtc >= startUtc && a.AttemptedAtUtc < endUtc).Sum(a => a.BillAmount));
        public Task<int> CountAttemptsSinceAsync(Guid accountId, DateTimeOffset windowStartUtc, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_attempts.Count(a => a.AccountId == accountId && a.AttemptedAtUtc >= windowStartUtc && a.AttemptedAtUtc <= nowUtc));
        public Task AddAttemptAsync(FraudPaymentAttempt attempt, CancellationToken cancellationToken = default) { _attempts.Add(attempt); return Task.CompletedTask; }
        public Task ReleaseDailyQuotaForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPaymentRepo : IPaymentRepository
    {
        private readonly object _sync = new();
        public List<Payment> Payments { get; } = [];
        private readonly List<IdempotencyRecord> _records = [];
        private readonly List<RefundRequest> _refunds = [];

        public Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            lock (_sync) return Task.FromResult(Payments.FirstOrDefault(p => p.PaymentId == paymentId));
        }
        public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default)
        {
            lock (_sync) return Task.FromResult(Payments.FirstOrDefault(p => string.Equals(p.PaymentReference, paymentReference, StringComparison.OrdinalIgnoreCase)));
        }
        public Task<IReadOnlyList<Payment>> GetForReconciliationAsync(DateTimeOffset startUtc, DateTimeOffset endUtcExclusive, string? billerCode, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                return Task.FromResult<IReadOnlyList<Payment>>(Payments
                    .Where(p => p.CreatedAtUtc >= startUtc && p.CreatedAtUtc < endUtcExclusive && (string.IsNullOrWhiteSpace(billerCode) || string.Equals(p.BillerCode, billerCode.Trim(), StringComparison.OrdinalIgnoreCase)))
                    .OrderBy(p => p.PaymentReference)
                    .ToList());
            }
        }
        public Task<IReadOnlyList<Payment>> GetByReferencesAsync(IReadOnlyCollection<string> paymentReferences, string billerCode, CancellationToken cancellationToken = default)
        {
            lock (_sync)
            {
                return Task.FromResult<IReadOnlyList<Payment>>(Payments
                    .Where(p => string.Equals(p.BillerCode, billerCode.Trim(), StringComparison.OrdinalIgnoreCase) && paymentReferences.Contains(p.PaymentReference, StringComparer.OrdinalIgnoreCase))
                    .OrderBy(p => p.PaymentReference, StringComparer.OrdinalIgnoreCase)
                    .ToList());
            }
        }
        public Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default)
        {
            lock (_sync) Payments.Add(payment);
            return Task.CompletedTask;
        }
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(Guid accountId, string idempotencyKey, CancellationToken cancellationToken = default)
        {
            lock (_sync) return Task.FromResult(_records.FirstOrDefault(r => r.AccountId == accountId && r.IdempotencyKey == idempotencyKey));
        }
        public Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
        {
            lock (_sync) _records.Add(record);
            return Task.CompletedTask;
        }
        public Task<RefundRequest?> GetRefundRequestByIdAsync(Guid refundRequestId, CancellationToken cancellationToken = default)
        {
            lock (_sync) return Task.FromResult(_refunds.FirstOrDefault(r => r.RefundRequestId == refundRequestId));
        }
        public Task<IReadOnlyList<RefundRequest>> GetRefundRequestsByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            lock (_sync) return Task.FromResult<IReadOnlyList<RefundRequest>>(_refunds.Where(r => r.PaymentId == paymentId).ToList());
        }
        public Task AddRefundRequestAsync(RefundRequest refundRequest, CancellationToken cancellationToken = default)
        {
            lock (_sync) _refunds.Add(refundRequest);
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
