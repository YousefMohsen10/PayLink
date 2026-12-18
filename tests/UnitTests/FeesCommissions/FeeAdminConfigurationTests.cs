using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using PayLink.Api.Endpoints;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Application.DTOs;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests.FeesCommissions;

public sealed class FeeAdminConfigurationTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Admin_runtime_fee_update_applies_immediately_and_writes_audit_log()
    {
        var repo = new InMemoryRepo(NowUtc);
        var clock = new FixedClock(NowUtc);
        var audit = new RecordingAuditLogger();
        var adminService = new FeeAdminConfigurationService(repo, clock, audit);
        var calculator = new FeeCalculatorService(repo);
        var adminId = Guid.NewGuid();

        var beforeQuote = await calculator.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 350.00m, NowUtc));
        Assert.Equal(2.50m, beforeQuote.ServiceFee);

        var updated = await adminService.UpdateConfigurationAsync(
            new UpdateFeeConfigRequest(
                Rules: [new FeeRuleInputDto("ELECTROCO", "ElectroCo Updated Fixed Fee", FeeType.Fixed, FixedAmount: 3.00m)],
                Reason: "Q1 tariff adjustment"),
            adminId,
            "Admin");

        var afterQuote = await calculator.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 350.00m, NowUtc));
        Assert.Equal(3.00m, afterQuote.ServiceFee);
        Assert.Equal(1.20m, afterQuote.AgentCommission);
        Assert.Contains(updated.ActiveRules, r => r.BillerCode == "ELECTROCO" && r.FixedAmount == 3.00m);

        var auditEntry = Assert.Single(audit.Entries);
        Assert.Equal(adminId, auditEntry.ActorId);
        Assert.Equal("Admin", auditEntry.ActorRole);
        Assert.Equal("UpdateFeeConfiguration", auditEntry.Action);
        Assert.NotNull(auditEntry.OldValue);
        Assert.NotNull(auditEntry.NewValue);
    }

    [Fact]
    public async Task Admin_cannot_activate_overlapping_promotions_on_two_billers_simultaneously()
    {
        var repo = new InMemoryRepo(NowUtc);
        var clock = new FixedClock(NowUtc);
        var adminService = new FeeAdminConfigurationService(repo, clock);

        await adminService.UpdateConfigurationAsync(
            new UpdateFeeConfigRequest(
                Promotion: new PromotionInputDto(
                    "ELECTROCO",
                    "ELEC-DEC",
                    "ElectroCo Free December",
                    0.00m,
                    NowUtc,
                    NowUtc.AddDays(5))),
            Guid.NewGuid(),
            "Admin");

        var ex = await Assert.ThrowsAsync<FeesDomainException>(() => adminService.UpdateConfigurationAsync(
            new UpdateFeeConfigRequest(
                Promotion: new PromotionInputDto(
                    "AQUACO",
                    "AQUA-DEC",
                    "AquaCo Overlapping Promo",
                    0.00m,
                    NowUtc.AddDays(1),
                    NowUtc.AddDays(3))),
            Guid.NewGuid(),
            "Admin"));

        Assert.Equal("OVERLAPPING_PROMOTION", ex.ErrorCode);
    }

    [Fact]
    public async Task Commission_settlement_skips_zero_fee_promotions_and_is_idempotent_by_payment()
    {
        var repo = new InMemoryRepo(NowUtc);
        var commRepo = new InMemoryCommissionRepo();
        var audit = new RecordingAuditLogger();
        var service = new CommissionSettlementService(repo, commRepo, audit);

        var paymentId = Guid.NewGuid();
        var agentId = Guid.NewGuid();

        // Zero-fee promo produces no commission record (AM-06)
        var promoCommission = await service.RecordCompletedAgentCommissionAsync(Guid.NewGuid(), agentId, 0.00m, NowUtc);
        Assert.Null(promoCommission);

        // Completed paid-fee transaction records 40% commission exactly once
        var first = await service.RecordCompletedAgentCommissionAsync(paymentId, agentId, 2.50m, NowUtc);
        var duplicate = await service.RecordCompletedAgentCommissionAsync(paymentId, agentId, 2.50m, NowUtc.AddSeconds(5));

        Assert.NotNull(first);
        Assert.Equal(1.00m, first!.Amount);
        Assert.Equal(first.CommissionId, duplicate!.CommissionId);
        Assert.Single(commRepo.Items);
        Assert.Single(audit.Entries);
    }

    [Fact]
    public async Task Fees_endpoint_enforces_admin_role_and_returns_400_on_invalid_payload()
    {
        var repo = new InMemoryRepo(NowUtc);
        var adminService = new FeeAdminConfigurationService(repo, new FixedClock(NowUtc));

        var customerContext = CreateHttpContext(Guid.NewGuid(), "Customer");
        var forbidden = await FeesEndpoints.UpdateFeesAsync(
            customerContext,
            new UpdateFeeConfigRequest(AgentCommissionRate: 0.45m),
            adminService,
            CancellationToken.None);

        Assert.IsType<StatusCodeHttpResult>(forbidden);
        Assert.Equal(StatusCodes.Status403Forbidden, ((StatusCodeHttpResult)forbidden).StatusCode);

        var adminContext = CreateHttpContext(Guid.NewGuid(), "Admin");
        var badRequest = await FeesEndpoints.UpdateFeesAsync(
            adminContext,
            new UpdateFeeConfigRequest(
                Rules: [new FeeRuleInputDto("ELECTROCO", "Negative Fee", FeeType.Fixed, FixedAmount: -1.00m)]),
            adminService,
            CancellationToken.None);

        var problem = Assert.IsType<ProblemHttpResult>(badRequest);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);

        var okResult = await FeesEndpoints.UpdateFeesAsync(
            adminContext,
            new UpdateFeeConfigRequest(AgentCommissionRate: 0.45m, Reason: "Promo bump"),
            adminService,
            CancellationToken.None);

        var ok = Assert.IsType<Ok<FeeConfigurationSnapshotDto>>(okResult);
        Assert.Equal(0.45m, ok.Value!.AgentCommissionRate);
    }

    private static DefaultHttpContext CreateHttpContext(Guid userId, string role)
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "TestAuth"));
        return context;
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : IDateTimeProvider
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }

    private sealed class RecordingAuditLogger : IAuditLogger
    {
        public List<AuditEntry> Entries { get; } = [];

        public Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryRepo : IFeeRuleRepository
    {
        private readonly List<FeeRule> _rules;
        private readonly List<Promotion> _promotions = [];
        private decimal _commissionRate = Commission.DefaultAgentCommissionRate;

        public InMemoryRepo(DateTimeOffset nowUtc)
        {
            _rules = DefaultFeeSchedule.CreateDefaultRules(nowUtc.AddDays(-1)).ToList();
        }

        public Task<FeeRule?> GetActiveRuleAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_rules.LastOrDefault(r =>
                string.Equals(r.BillerCode, billerCode, StringComparison.OrdinalIgnoreCase) && r.IsEffectiveAt(atUtc)));

        public Task<IReadOnlyList<FeeRule>> GetAllRulesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<FeeRule>>(_rules.ToList());

        public Task SaveRuleAsync(FeeRule rule, CancellationToken cancellationToken = default)
        {
            _rules.RemoveAll(r => r.FeeRuleId == rule.FeeRuleId);
            _rules.Add(rule);
            return Task.CompletedTask;
        }

        public Task<Promotion?> GetActivePromotionForBillerAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_promotions.LastOrDefault(p =>
                string.Equals(p.BillerCode, billerCode, StringComparison.OrdinalIgnoreCase) && p.IsActiveAt(atUtc)));

        public Task<IReadOnlyList<Promotion>> GetAllPromotionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Promotion>>(_promotions.ToList());

        public Task SavePromotionAsync(Promotion promotion, CancellationToken cancellationToken = default)
        {
            _promotions.RemoveAll(p => string.Equals(p.PromotionCode, promotion.PromotionCode, StringComparison.OrdinalIgnoreCase));
            _promotions.Add(promotion);
            return Task.CompletedTask;
        }

        public Task<decimal> GetAgentCommissionRateAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_commissionRate);

        public Task SaveAgentCommissionRateAsync(decimal commissionRate, CancellationToken cancellationToken = default)
        {
            _commissionRate = commissionRate;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryCommissionRepo : ICommissionRepository
    {
        public List<Commission> Items { get; } = [];

        public Task<Commission?> GetByPaymentIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
            => Task.FromResult(Items.FirstOrDefault(c => c.PaymentId == paymentId));

        public Task AddAsync(Commission commission, CancellationToken cancellationToken = default)
        {
            Items.Add(commission);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
