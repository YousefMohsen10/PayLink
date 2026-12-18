using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using PayLink.Modules.FeesCommissions.Domain.Strategies;
using Xunit;

namespace PayLink.UnitTests.FeesCommissions;

public sealed class FeeStrategyTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Resolver_maps_each_fee_type_to_its_concrete_strategy()
    {
        var fixedRule = FeeRule.CreateFixed("ELECTROCO", "ElectroCo Fixed", 2.50m, NowUtc.AddDays(-1));
        var percentRule = FeeRule.CreatePercentage("TOPUPNET", "TopUpNet Percent", 0.015m, 1.00m, null, NowUtc.AddDays(-1));
        var tieredRule = FeeRule.CreateTiered("NETCO", "NetCo Tiered", [(0.01m, 200.00m, 2.00m), (200.01m, null, 4.00m)], NowUtc.AddDays(-1));

        Assert.IsType<FixedFeeStrategy>(fixedRule.ResolveStrategy());
        Assert.IsType<PercentageFeeStrategy>(percentRule.ResolveStrategy());
        Assert.IsType<TieredFeeStrategy>(tieredRule.ResolveStrategy());
    }

    [Fact]
    public void Percentage_strategy_applies_both_floor_and_optional_ceiling()
    {
        var strategy = new PercentageFeeStrategy(0.02m, minimumFee: 1.00m, maximumFee: 15.00m);

        Assert.Equal(1.00m, strategy.Calculate(25.00m));   // 0.50 -> floored to 1.00
        Assert.Equal(5.00m, strategy.Calculate(250.00m));  // 5.00 within bounds
        Assert.Equal(15.00m, strategy.Calculate(2000.00m)); // 40.00 -> capped at 15.00
    }

    [Fact]
    public void Promotion_strategy_decorates_inner_strategy_only_within_active_window()
    {
        var inner = new FixedFeeStrategy(2.50m);
        var promo = new Promotion("ELECTROCO", "PROMO-DEC", "December Promo", 0.00m, NowUtc.AddHours(-1), NowUtc.AddHours(1));

        var activeStrategy = new PromotionFeeStrategy(inner, promo, NowUtc);
        var expiredStrategy = new PromotionFeeStrategy(inner, promo, NowUtc.AddHours(2));

        Assert.Equal(0.00m, activeStrategy.Calculate(350.00m));
        Assert.Equal((0.00m, 2.50m), activeStrategy.CalculateWithDiscount(350.00m));
        Assert.Equal(2.50m, expiredStrategy.Calculate(350.00m));
        Assert.Equal((2.50m, 0.00m), expiredStrategy.CalculateWithDiscount(350.00m));
    }

    [Fact]
    public void Overlapping_promotions_are_detected_by_domain_rule()
    {
        var first = new Promotion("ELECTROCO", "P1", "Promo 1", 0.00m, NowUtc, NowUtc.AddDays(3));
        var overlapping = new Promotion("AQUACO", "P2", "Promo 2", 0.00m, NowUtc.AddDays(2), NowUtc.AddDays(5));
        var disjoint = new Promotion("TOPUPNET", "P3", "Promo 3", 0.00m, NowUtc.AddDays(4), NowUtc.AddDays(6));

        Assert.True(first.OverlapsWith(overlapping));
        Assert.False(first.OverlapsWith(disjoint));
    }

    [Fact]
    public void Commission_tracks_pending_paid_and_cancelled_states()
    {
        var commission = Commission.CreateForCompletedPayment(Guid.NewGuid(), Guid.NewGuid(), 2.50m, NowUtc);
        Assert.Equal(CommissionStatus.Pending, commission.Status);

        var ledgerEntryId = Guid.NewGuid();
        commission.MarkPaid(ledgerEntryId, NowUtc.AddSeconds(2));
        Assert.Equal(CommissionStatus.Paid, commission.Status);
        Assert.Equal(ledgerEntryId, commission.LedgerEntryId);

        Assert.Throws<FeesDomainException>(() => commission.Cancel());

        var other = Commission.CreateForCompletedPayment(Guid.NewGuid(), Guid.NewGuid(), 1.50m, NowUtc);
        other.Cancel();
        Assert.Equal(CommissionStatus.Cancelled, other.Status);
        Assert.Throws<FeesDomainException>(() => other.MarkPaid(Guid.NewGuid(), NowUtc));
    }
}
