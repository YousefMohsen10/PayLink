using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.Modules.FeesCommissions.Application.Abstractions;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using Xunit;

namespace PayLink.UnitTests.FeesCommissions;

public sealed class FeeCalculationTests
{
    private static readonly DateTimeOffset BaselineUtc = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("ELECTROCO", 350.00, 2.50, 1.00)]
    [InlineData("AQUACO", 120.00, 2.50, 1.00)]
    public async Task Fixed_fee_billers_charge_2_50_egp_and_40_percent_agent_commission(
        string billerCode,
        decimal billAmount,
        decimal expectedFee,
        decimal expectedCommission)
    {
        var repository = InMemoryFeeRuleRepository.CreateWithDefaultSection26Rules(BaselineUtc);
        var service = new FeeCalculatorService(repository);

        var quote = await service.CalculateAsync(new FeeCalculationRequest(billerCode, billAmount, BaselineUtc));

        Assert.Equal(expectedFee, quote.ServiceFee);
        Assert.Equal(0.00m, quote.PromoApplied);
        Assert.Equal(expectedCommission, quote.AgentCommission);
    }

    [Theory]
    [InlineData(50.00, 1.00, 0.40)]   // 1.5% of 50.00 = 0.75 < min 1.00 -> 1.00
    [InlineData(66.66, 1.00, 0.40)]   // 1.5% of 66.66 = 0.9999 -> rounds to 1.00
    [InlineData(67.00, 1.01, 0.40)]   // 1.5% of 67.00 = 1.005 -> AwayFromZero = 1.01; 40% = 0.404 -> 0.40
    [InlineData(100.00, 1.50, 0.60)]  // 1.5% of 100.00 = 1.50; 40% = 0.60
    [InlineData(235.00, 3.53, 1.41)]  // 1.5% of 235.00 = 3.525 -> AwayFromZero = 3.53; 40% = 1.412 -> 1.41
    public async Task Percentage_fee_enforces_minimum_and_away_from_zero_rounding(
        decimal billAmount,
        decimal expectedFee,
        decimal expectedCommission)
    {
        var repository = InMemoryFeeRuleRepository.CreateWithDefaultSection26Rules(BaselineUtc);
        var service = new FeeCalculatorService(repository);

        var quote = await service.CalculateAsync(new FeeCalculationRequest("TOPUPNET", billAmount, BaselineUtc));

        Assert.Equal(expectedFee, quote.ServiceFee);
        Assert.Equal(0.00m, quote.PromoApplied);
        Assert.Equal(expectedCommission, quote.AgentCommission);
    }

    [Theory]
    [InlineData(5.00, 2.00, 0.80)]
    [InlineData(200.00, 2.00, 0.80)]  // Exact boundary <= 200.00 EGP
    [InlineData(200.01, 4.00, 1.60)]  // Just above boundary > 200.00 EGP
    [InlineData(1500.00, 4.00, 1.60)]
    public async Task Tiered_internet_fee_switches_at_exact_200_egp_boundary(
        decimal billAmount,
        decimal expectedFee,
        decimal expectedCommission)
    {
        var repository = InMemoryFeeRuleRepository.CreateWithDefaultSection26Rules(BaselineUtc);
        var service = new FeeCalculatorService(repository);

        var quote = await service.CalculateAsync(new FeeCalculationRequest("NETCO", billAmount, BaselineUtc));

        Assert.Equal(expectedFee, quote.ServiceFee);
        Assert.Equal(0.00m, quote.PromoApplied);
        Assert.Equal(expectedCommission, quote.AgentCommission);
    }

    [Fact]
    public async Task Active_single_biller_promotion_waives_fee_and_agent_commission_only_for_target_biller()
    {
        var repository = InMemoryFeeRuleRepository.CreateWithDefaultSection26Rules(BaselineUtc);
        await repository.SavePromotionAsync(new Promotion(
            "ELECTROCO",
            "PROMO-ELEC-ZERO",
            "Zero Fee Electricity Week",
            0.00m,
            BaselineUtc.AddHours(-1),
            BaselineUtc.AddHours(24)));

        var service = new FeeCalculatorService(repository);

        var electroQuote = await service.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 350.00m, BaselineUtc));
        var aquaQuote = await service.CalculateAsync(new FeeCalculationRequest("AQUACO", 120.00m, BaselineUtc));
        var topUpQuote = await service.CalculateAsync(new FeeCalculationRequest("TOPUPNET", 100.00m, BaselineUtc));

        Assert.Equal(0.00m, electroQuote.ServiceFee);
        Assert.Equal(2.50m, electroQuote.PromoApplied);
        Assert.Equal(0.00m, electroQuote.AgentCommission);

        Assert.Equal(2.50m, aquaQuote.ServiceFee);
        Assert.Equal(0.00m, aquaQuote.PromoApplied);
        Assert.Equal(1.00m, aquaQuote.AgentCommission);

        Assert.Equal(1.50m, topUpQuote.ServiceFee);
        Assert.Equal(0.00m, topUpQuote.PromoApplied);
        Assert.Equal(0.60m, topUpQuote.AgentCommission);
    }

    [Fact]
    public async Task Expired_or_future_promotion_reverts_automatically_to_standard_fee()
    {
        var repository = InMemoryFeeRuleRepository.CreateWithDefaultSection26Rules(BaselineUtc);
        var promoStart = BaselineUtc.AddHours(2);
        var promoEnd = BaselineUtc.AddHours(6);
        await repository.SavePromotionAsync(new Promotion(
            "ELECTROCO",
            "PROMO-WINDOW",
            "Flash Electricity Promo",
            0.00m,
            promoStart,
            promoEnd));

        var service = new FeeCalculatorService(repository);

        var beforePromo = await service.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 350.00m, promoStart.AddSeconds(-1)));
        var duringPromo = await service.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 350.00m, promoStart));
        var afterPromo = await service.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 350.00m, promoEnd.AddSeconds(1)));

        Assert.Equal(2.50m, beforePromo.ServiceFee);
        Assert.Equal(0.00m, beforePromo.PromoApplied);

        Assert.Equal(0.00m, duringPromo.ServiceFee);
        Assert.Equal(2.50m, duringPromo.PromoApplied);
        Assert.Equal(0.00m, duringPromo.AgentCommission);

        Assert.Equal(2.50m, afterPromo.ServiceFee);
        Assert.Equal(0.00m, afterPromo.PromoApplied);
        Assert.Equal(1.00m, afterPromo.AgentCommission);
    }

    [Fact]
    public async Task Zero_or_negative_bill_amount_is_rejected_with_domain_exception()
    {
        var repository = InMemoryFeeRuleRepository.CreateWithDefaultSection26Rules(BaselineUtc);
        var service = new FeeCalculatorService(repository);

        var zeroEx = await Assert.ThrowsAsync<FeesDomainException>(
            () => service.CalculateAsync(new FeeCalculationRequest("ELECTROCO", 0.00m, BaselineUtc)));
        var negEx = await Assert.ThrowsAsync<FeesDomainException>(
            () => service.CalculateAsync(new FeeCalculationRequest("ELECTROCO", -10.00m, BaselineUtc)));

        Assert.Equal("INVALID_BILL_AMOUNT", zeroEx.ErrorCode);
        Assert.Equal("INVALID_BILL_AMOUNT", negEx.ErrorCode);
    }

    [Fact]
    public void Promotion_with_end_before_start_throws_domain_exception()
    {
        var ex = Assert.Throws<FeesDomainException>(() => new Promotion(
            "AQUACO",
            "BAD-WINDOW",
            "Invalid Promo",
            0.00m,
            BaselineUtc.AddHours(5),
            BaselineUtc.AddHours(1)));

        Assert.Equal("INVALID_PROMOTION_WINDOW", ex.ErrorCode);
    }

    [Fact]
    public void Commission_calculates_exact_40_percent_and_returns_zero_on_zero_fee()
    {
        Assert.Equal(1.00m, Commission.CalculateAmount(2.50m));
        Assert.Equal(0.60m, Commission.CalculateAmount(1.50m));
        Assert.Equal(0.00m, Commission.CalculateAmount(0.00m));

        var commission = Commission.CreateForCompletedPayment(
            Guid.NewGuid(),
            Guid.NewGuid(),
            2.50m,
            BaselineUtc);

        Assert.Equal(1.00m, commission.Amount);
        Assert.Equal(0.40m, commission.CommissionRate);
    }

    private sealed class InMemoryFeeRuleRepository : IFeeRuleRepository
    {
        private readonly List<FeeRule> _rules = [];
        private readonly List<Promotion> _promotions = [];
        private decimal _commissionRate = Commission.DefaultAgentCommissionRate;

        public static InMemoryFeeRuleRepository CreateWithDefaultSection26Rules(DateTimeOffset effectiveFromUtc)
        {
            var repo = new InMemoryFeeRuleRepository();
            repo._rules.Add(FeeRule.CreateFixed("ELECTROCO", "ElectroCo Standard Fixed Fee", 2.50m, effectiveFromUtc.AddDays(-1)));
            repo._rules.Add(FeeRule.CreateFixed("AQUACO", "AquaCo Standard Fixed Fee", 2.50m, effectiveFromUtc.AddDays(-1)));
            repo._rules.Add(FeeRule.CreatePercentage("TOPUPNET", "TopUpNet Mobile Top-Up Fee", 0.015m, 1.00m, null, effectiveFromUtc.AddDays(-1)));
            repo._rules.Add(FeeRule.CreateTiered(
                "NETCO",
                "NetCo Internet Tiered Fee",
                [(0.01m, 200.00m, 2.00m), (200.01m, null, 4.00m)],
                effectiveFromUtc.AddDays(-1)));
            return repo;
        }

        public Task<FeeRule?> GetActiveRuleAsync(string billerCode, DateTimeOffset atUtc, CancellationToken cancellationToken = default)
            => Task.FromResult(_rules.LastOrDefault(r =>
                string.Equals(r.BillerCode, billerCode, StringComparison.OrdinalIgnoreCase) && r.IsEffectiveAt(atUtc)));

        public Task<IReadOnlyList<FeeRule>> GetAllRulesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<FeeRule>>(_rules.ToList());

        public Task SaveRuleAsync(FeeRule rule, CancellationToken cancellationToken = default)
        {
            _rules.RemoveAll(existing => existing.FeeRuleId == rule.FeeRuleId);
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
            _promotions.RemoveAll(existing => existing.PromotionId == promotion.PromotionId);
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
}
