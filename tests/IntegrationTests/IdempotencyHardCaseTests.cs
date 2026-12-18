using PayLink.BuildingBlocks.Application.Contracts;
using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.BuildingBlocks.Application.Contracts.BillerIntegration;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence;
using PayLink.Modules.FraudChecks.Application.Abstractions;
using PayLink.Modules.FraudChecks.Application.Services;
using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Application.DTOs;
using PayLink.Modules.PaymentProcessing.Application.Services;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using Xunit;

namespace PayLink.IntegrationTests;

/// <summary>
/// Hard Case #1 (HC-1): Mobile app sends identical payment twice due to slow network.
/// Composes the real FeesCommissions, FraudChecks, and PaymentProcessing modules end-to-end.
/// </summary>
public sealed class IdempotencyHardCaseTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 21, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task HC1_duplicate_submission_charges_once_and_mismatched_payload_returns_409_across_real_modules()
    {
        var clock = new FixedClock(NowUtc);
        var feeRepo = new InMemoryFeeRepo(NowUtc);
        var fraudRepo = new InMemoryFraudRepo(NowUtc);
        var paymentRepo = new InMemoryPaymentRepo();
        var wallet = new CountingWallet();
        var biller = new CountingBillerGateway();
        var events = new RecordingEvents();

        var feeCalculator = new FeeCalculatorService(feeRepo);
        var fraudAssessment = new FraudAssessmentService(fraudRepo);
        var orchestrator = new PaymentOrchestratorService(
            paymentRepo,
            new ActiveCatalog(),
            feeCalculator,
            fraudAssessment,
            wallet,
            biller,
            events,
            clock);

        var customerA = Guid.NewGuid();
        var customerB = Guid.NewGuid();
        var cmd = new PayBillCommand(
            "ELECTROCO",
            "ELEC-BILL",
            350.00m,
            new Dictionary<string, string> { ["meterNumber"] = "MTR-9001" });

        // 1. Original submission succeeds (350.00 + 2.50 = 352.50 EGP)
        var first = await orchestrator.PayBillAsync(cmd, customerA, "Customer", "hc1-mobile-retry-key");
        Assert.Equal(200, first.HttpStatusCode);
        Assert.False(first.IsIdempotentReplay);
        Assert.Equal(352.50m, first.Payment!.TotalAmount);
        Assert.Equal("Completed", first.Payment.State);

        // 2. Mobile app retries identical payload with same key -> returns exact first result, ZERO extra holds/biller calls
        var replay = await orchestrator.PayBillAsync(cmd, customerA, "Customer", "hc1-mobile-retry-key");
        Assert.Equal(200, replay.HttpStatusCode);
        Assert.True(replay.IsIdempotentReplay);
        Assert.Equal(first.Payment.PaymentId, replay.Payment!.PaymentId);
        Assert.Equal(1, wallet.HoldCalls);
        Assert.Equal(1, wallet.CaptureCalls);
        Assert.Equal(1, biller.PayCalls);

        // 3. Same account reuses same key with changed amount -> 409 Conflict
        var mismatch = await orchestrator.PayBillAsync(
            cmd with { BillAmount = 375.00m },
            customerA,
            "Customer",
            "hc1-mobile-retry-key");
        Assert.Equal(409, mismatch.HttpStatusCode);
        Assert.Equal("IDEMPOTENCY_KEY_PAYLOAD_MISMATCH", mismatch.ErrorCode);
        Assert.Equal(1, wallet.HoldCalls);

        // 4. Different account using the same key string is isolated by (AccountId, IdempotencyKey)
        var otherAccountResult = await orchestrator.PayBillAsync(cmd, customerB, "Customer", "hc1-mobile-retry-key");
        Assert.Equal(200, otherAccountResult.HttpStatusCode);
        Assert.False(otherAccountResult.IsIdempotentReplay);
        Assert.NotEqual(first.Payment.PaymentId, otherAccountResult.Payment!.PaymentId);
        Assert.Equal(2, wallet.HoldCalls);
        Assert.Equal(2, biller.PayCalls);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class ActiveCatalog : IBillerCatalog
    {
        public Task<BillerServiceDefinition?> GetActiveServiceAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default)
            => Task.FromResult<BillerServiceDefinition?>(new(billerCode, serviceCode, 5.00m, 10_000.00m, []));

        public Task<InputValidationResult> ValidateInputsAsync(string billerCode, string serviceCode, IReadOnlyDictionary<string, string> inputs, CancellationToken cancellationToken = default)
            => Task.FromResult(InputValidationResult.Valid());
    }

    private sealed class CountingWallet : IWalletOperations
    {
        public int HoldCalls { get; private set; }
        public int CaptureCalls { get; private set; }

        public Task<WalletBalances> GetBalancesAsync(Guid accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(new WalletBalances(5000m, 0m));

        public Task<OperationResult<WalletHoldResult>> PlaceHoldAsync(WalletHoldRequest request, CancellationToken cancellationToken = default)
        {
            HoldCalls++;
            return Task.FromResult(OperationResult<WalletHoldResult>.Success(new WalletHoldResult(Guid.NewGuid(), 5000m - request.Amount, request.Amount)));
        }

        public Task<OperationResult> CaptureHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
        {
            CaptureCalls++;
            return Task.FromResult(OperationResult.Success());
        }

        public Task<OperationResult> ReleaseHoldAsync(Guid paymentId, CancellationToken cancellationToken = default)
            => Task.FromResult(OperationResult.Success());

        public Task<OperationResult> CreditRefundAsync(WalletRefundRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(OperationResult.Success());
    }

    private sealed class CountingBillerGateway : IBillerGateway
    {
        public int PayCalls { get; private set; }

        public Task<OperationResult<BillerInquiryResult>> InquireAsync(BillerInquiryRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(OperationResult<BillerInquiryResult>.Success(new BillerInquiryResult(350.00m, "EGP", "Customer", "REF-1")));

        public Task<OperationResult<BillerPaymentResult>> PayAsync(BillerPaymentRequest request, CancellationToken cancellationToken = default)
        {
            PayCalls++;
            return Task.FromResult(OperationResult<BillerPaymentResult>.Success(
                new BillerPaymentResult(BillerPaymentStatus.Completed, $"ELEC-{PayCalls}", "Paid")));
        }

        public Task<OperationResult<BillerPaymentStatus>> CheckStatusAsync(BillerStatusRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(OperationResult<BillerPaymentStatus>.Success(BillerPaymentStatus.Completed));
    }

    private sealed class RecordingEvents : IIntegrationEventPublisher
    {
        public List<IIntegrationEvent> Items { get; } = [];

        public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default) where TEvent : IIntegrationEvent
        {
            Items.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryFeeRepo(DateTimeOffset nowUtc) : IFeeRuleRepository
    {
        private readonly List<FeeRule> _rules = DefaultFeeSchedule.CreateDefaultRules(nowUtc.AddDays(-1)).ToList();
        private readonly List<Promotion> _promos = [];
        private decimal _rate = Commission.DefaultAgentCommissionRate;

        public Task<FeeRule?> GetActiveRuleAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_rules.LastOrDefault(r => string.Equals(r.BillerCode, billerCode, StringComparison.OrdinalIgnoreCase) && r.IsEffectiveAt(atUtc)));

        public Task<IReadOnlyList<FeeRule>> GetAllRulesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<FeeRule>>(_rules);
        public Task SaveRuleAsync(FeeRule rule, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Promotion?> GetActivePromotionForBillerAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default) => Task.FromResult<Promotion?>(null);
        public Task<IReadOnlyList<Promotion>> GetAllPromotionsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Promotion>>(_promos);
        public Task SavePromotionAsync(Promotion promotion, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<decimal> GetAgentCommissionRateAsync(CancellationToken cancellationToken = default) => Task.FromResult(_rate);
        public Task SaveAgentCommissionRateAsync(decimal commissionRate, CancellationToken cancellationToken = default) { _rate = commissionRate; return Task.CompletedTask; }
    }

    private sealed class InMemoryFraudRepo(DateTimeOffset nowUtc) : IFraudRepository
    {
        private readonly FraudConfiguration _config = FraudConfiguration.CreateDefault(nowUtc);
        private readonly Dictionary<Guid, AccountBlockState> _states = [];
        private readonly List<FraudPaymentAttempt> _attempts = [];

        public Task<FraudConfiguration> GetOrCreateConfigurationAsync(DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.FromResult(_config);
        public Task SaveConfigurationAsync(FraudConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<AccountBlockState> GetOrCreateAccountStateAsync(Guid accountId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
        {
            if (!_states.TryGetValue(accountId, out var state))
            {
                state = new AccountBlockState(accountId, nowUtc);
                _states[accountId] = state;
            }

            return Task.FromResult(state);
        }

        public Task SaveAccountStateAsync(AccountBlockState state, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<decimal> GetDailyActiveBillTotalAsync(Guid accountId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_attempts.Where(a => a.AccountId == accountId && a.Status == FraudAttemptStatus.Active && a.AttemptedAtUtc >= startUtc && a.AttemptedAtUtc < endUtc).Sum(a => a.BillAmount));

        public Task<int> CountAttemptsSinceAsync(Guid accountId, DateTimeOffset windowStartUtc, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_attempts.Count(a => a.AccountId == accountId && a.AttemptedAtUtc >= windowStartUtc && a.AttemptedAtUtc <= nowUtc));

        public Task AddAttemptAsync(FraudPaymentAttempt attempt, CancellationToken cancellationToken = default)
        {
            _attempts.Add(attempt);
            return Task.CompletedTask;
        }

        public Task ReleaseDailyQuotaForPaymentAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPaymentRepo : IPaymentRepository
    {
        private readonly List<Payment> _payments = [];
        private readonly List<IdempotencyRecord> _records = [];
        private readonly List<RefundRequest> _refunds = [];

        public Task<Payment?> GetByIdAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.FromResult(_payments.FirstOrDefault(p => p.PaymentId == paymentId));
        public Task<Payment?> GetByReferenceAsync(string paymentReference, CancellationToken cancellationToken = default) => Task.FromResult(_payments.FirstOrDefault(p => p.PaymentReference == paymentReference));
        public Task<IReadOnlyList<Payment>> GetForReconciliationAsync(DateTimeOffset startUtc, DateTimeOffset endUtcExclusive, string? billerCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Payment>>(_payments
                .Where(p => p.CreatedAtUtc >= startUtc && p.CreatedAtUtc < endUtcExclusive && (string.IsNullOrWhiteSpace(billerCode) || string.Equals(p.BillerCode, billerCode.Trim(), StringComparison.OrdinalIgnoreCase)))
                .OrderBy(p => p.PaymentReference)
                .ToList());
        public Task<IReadOnlyList<Payment>> GetByReferencesAsync(IReadOnlyCollection<string> paymentReferences, string billerCode, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Payment>>(_payments
                .Where(p => string.Equals(p.BillerCode, billerCode.Trim(), StringComparison.OrdinalIgnoreCase) && paymentReferences.Contains(p.PaymentReference, StringComparer.OrdinalIgnoreCase))
                .OrderBy(p => p.PaymentReference, StringComparer.OrdinalIgnoreCase)
                .ToList());
        public Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken = default) { _payments.Add(payment); return Task.CompletedTask; }
        public Task<IdempotencyRecord?> GetIdempotencyRecordAsync(Guid accountId, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult(_records.FirstOrDefault(r => r.AccountId == accountId && r.IdempotencyKey == idempotencyKey));
        public Task AddIdempotencyRecordAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) { _records.Add(record); return Task.CompletedTask; }
        public Task<RefundRequest?> GetRefundRequestByIdAsync(Guid refundRequestId, CancellationToken cancellationToken = default) => Task.FromResult(_refunds.FirstOrDefault(r => r.RefundRequestId == refundRequestId));
        public Task<IReadOnlyList<RefundRequest>> GetRefundRequestsByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RefundRequest>>(_refunds.Where(r => r.PaymentId == paymentId).ToList());
        public Task AddRefundRequestAsync(RefundRequest refundRequest, CancellationToken cancellationToken = default) { _refunds.Add(refundRequest); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
