using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Domain.Enums;
using PayLink.Modules.FraudChecks.Domain.Exceptions;
using PayLink.Modules.FraudChecks.Domain.Services;
using PayLink.Modules.FraudChecks.Domain.ValueObjects;
using Xunit;

namespace PayLink.UnitTests.FraudChecks;

public sealed class FraudRuleTests
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 17, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Blocked_account_rule_short_circuits_before_limits_and_velocity()
    {
        var config = FraudConfiguration.CreateDefault(NowUtc);
        var evaluator = new FraudRuleEvaluator();

        // Even though amount is below min (1.00) and velocity is exceeded (10), blocked check MUST short-circuit first.
        var context = new FraudEvaluationContext(
            Guid.NewGuid(),
            BillAmount: 1.00m,
            AccountVerificationTier.Basic,
            IsManuallyBlocked: true,
            ManualBlockReason: "Suspected takeover",
            VelocityBlockedUntilUtc: null,
            DailyBillAmountTotal: 9_999.00m,
            PriorAttemptsInWindow: 10,
            EvaluatedAtUtc: NowUtc);

        var outcome = evaluator.Evaluate(context, config);

        Assert.False(outcome.IsApproved);
        Assert.Equal("ACCOUNT_BLOCKED", outcome.ReasonCode);
        Assert.Contains("Suspected takeover", outcome.Message);
        Assert.False(outcome.TriggerVelocityBlock);
    }

    [Fact]
    public void Velocity_blocked_account_rejects_until_expiry_and_allows_after_expiry()
    {
        var config = FraudConfiguration.CreateDefault(NowUtc);
        var evaluator = new FraudRuleEvaluator();
        var expiry = NowUtc.AddMinutes(10);

        var duringBlock = new FraudEvaluationContext(
            Guid.NewGuid(), 100.00m, AccountVerificationTier.Basic,
            false, null, expiry, 0m, 0, NowUtc.AddMinutes(5));

        var afterExpiry = new FraudEvaluationContext(
            Guid.NewGuid(), 100.00m, AccountVerificationTier.Basic,
            false, null, expiry, 0m, 0, expiry);

        var blockedOutcome = evaluator.Evaluate(duringBlock, config);
        var allowedOutcome = evaluator.Evaluate(afterExpiry, config);

        Assert.False(blockedOutcome.IsApproved);
        Assert.Equal("ACCOUNT_BLOCKED", blockedOutcome.ReasonCode);
        Assert.Contains(expiry.ToString("O"), blockedOutcome.Message);
        Assert.True(allowedOutcome.IsApproved);
    }

    [Theory]
    [InlineData(4.99, false, "BELOW_MIN_SINGLE_PAYMENT")]
    [InlineData(5.00, true, null)]
    [InlineData(10000.00, true, null)]
    [InlineData(10000.01, false, "EXCEEDS_MAX_SINGLE_PAYMENT")]
    public void Single_payment_bounds_enforce_5_to_10000_egp_on_bill_amount_only(
        decimal billAmount,
        bool expectedApproved,
        string? expectedReasonCode)
    {
        var config = FraudConfiguration.CreateDefault(NowUtc);
        var evaluator = new FraudRuleEvaluator();
        var context = new FraudEvaluationContext(
            Guid.NewGuid(),
            billAmount,
            AccountVerificationTier.Verified,
            false,
            null,
            null,
            DailyBillAmountTotal: 0m,
            PriorAttemptsInWindow: 0,
            EvaluatedAtUtc: NowUtc);

        var outcome = evaluator.Evaluate(context, config);

        Assert.Equal(expectedApproved, outcome.IsApproved);
        Assert.Equal(expectedReasonCode, outcome.ReasonCode);
    }

    [Fact]
    public void Basic_daily_limit_allows_exact_5000_bill_amount_and_rejects_excess_with_remaining_allowance()
    {
        var config = FraudConfiguration.CreateDefault(NowUtc);
        var evaluator = new FraudRuleEvaluator();

        var exactBoundary = new FraudEvaluationContext(
            Guid.NewGuid(), 5000.00m, AccountVerificationTier.Basic,
            false, null, null, DailyBillAmountTotal: 0.00m, PriorAttemptsInWindow: 0, NowUtc);

        var exceeded = new FraudEvaluationContext(
            Guid.NewGuid(), 600.00m, AccountVerificationTier.Basic,
            false, null, null, DailyBillAmountTotal: 4500.00m, PriorAttemptsInWindow: 1, NowUtc);

        Assert.True(evaluator.Evaluate(exactBoundary, config).IsApproved);

        var rejected = evaluator.Evaluate(exceeded, config);
        Assert.False(rejected.IsApproved);
        Assert.Equal("DAILY_LIMIT_EXCEEDED", rejected.ReasonCode);
        Assert.Contains("500.00", rejected.Message);
    }

    [Fact]
    public void Verified_daily_limit_allows_up_to_30000_egp_and_rejects_next_5_egp_bill()
    {
        var config = FraudConfiguration.CreateDefault(NowUtc);
        var evaluator = new FraudRuleEvaluator();

        var atLimit = new FraudEvaluationContext(
            Guid.NewGuid(), 5000.00m, AccountVerificationTier.Verified,
            false, null, null, DailyBillAmountTotal: 25_000.00m, PriorAttemptsInWindow: 0, NowUtc);

        var overLimit = new FraudEvaluationContext(
            Guid.NewGuid(), 5.00m, AccountVerificationTier.Verified,
            false, null, null, DailyBillAmountTotal: 30_000.00m, PriorAttemptsInWindow: 0, NowUtc);

        Assert.True(evaluator.Evaluate(atLimit, config).IsApproved);

        var rejected = evaluator.Evaluate(overLimit, config);
        Assert.False(rejected.IsApproved);
        Assert.Equal("DAILY_LIMIT_EXCEEDED", rejected.ReasonCode);
    }

    [Fact]
    public void Velocity_rule_allows_5th_attempt_and_blocks_6th_attempt_in_60_seconds()
    {
        var config = FraudConfiguration.CreateDefault(NowUtc);
        var evaluator = new FraudRuleEvaluator();

        var fifthAttempt = new FraudEvaluationContext(
            Guid.NewGuid(), 100.00m, AccountVerificationTier.Basic,
            false, null, null, 400.00m, PriorAttemptsInWindow: 4, NowUtc);

        var sixthAttempt = new FraudEvaluationContext(
            Guid.NewGuid(), 100.00m, AccountVerificationTier.Basic,
            false, null, null, 500.00m, PriorAttemptsInWindow: 5, NowUtc);

        Assert.True(evaluator.Evaluate(fifthAttempt, config).IsApproved);

        var rejected = evaluator.Evaluate(sixthAttempt, config);
        Assert.False(rejected.IsApproved);
        Assert.Equal("VELOCITY_LIMIT_EXCEEDED", rejected.ReasonCode);
        Assert.True(rejected.TriggerVelocityBlock);
    }

    [Fact]
    public void Cairo_business_day_rolls_over_at_midnight_egypt_time()
    {
        // December in Cairo is UTC+2: 2026-12-17 21:59:59 UTC = 23:59:59 Cairo (Dec 17)
        // 2026-12-17 22:00:00 UTC = 00:00:00 Cairo (Dec 18)
        var beforeMidnightCairo = new DateTimeOffset(2026, 12, 17, 21, 59, 59, TimeSpan.Zero);
        var atMidnightCairo = new DateTimeOffset(2026, 12, 17, 22, 0, 0, TimeSpan.Zero);

        var (start1, end1) = CairoBusinessDay.GetUtcBounds(beforeMidnightCairo);
        var (start2, end2) = CairoBusinessDay.GetUtcBounds(atMidnightCairo);

        Assert.Equal(new DateTimeOffset(2026, 12, 16, 22, 0, 0, TimeSpan.Zero), start1);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 22, 0, 0, TimeSpan.Zero), end1);
        Assert.Equal(end1, start2);
        Assert.Equal(new DateTimeOffset(2026, 12, 18, 22, 0, 0, TimeSpan.Zero), end2);
    }

    [Fact]
    public void Manual_block_and_unblock_require_mandatory_reason_and_clear_velocity_block()
    {
        var state = new AccountBlockState(Guid.NewGuid(), NowUtc);

        Assert.Throws<FraudDomainException>(() => state.BlockManually("   ", NowUtc));
        Assert.Throws<FraudDomainException>(() => state.UnblockManually("", NowUtc));

        state.ApplyVelocityBlock(NowUtc.AddMinutes(10), "Velocity exceeded", NowUtc);
        Assert.True(state.IsCurrentlyBlocked(NowUtc.AddMinutes(1)));

        state.UnblockManually("Verified customer identity via call", NowUtc.AddMinutes(2));
        Assert.False(state.IsCurrentlyBlocked(NowUtc.AddMinutes(2)));
        Assert.Null(state.VelocityBlockedUntilUtc);
    }
}
