using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;
using PayLink.Modules.FeesCommissions.Domain.Strategies;
using PayLink.Modules.FeesCommissions.Domain.ValueObjects;

namespace PayLink.Modules.FeesCommissions.Domain.Entities;

public sealed class FeeRule
{
    private readonly List<FeeTier> _tiers = [];

    public Guid FeeRuleId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public Guid? BillerServiceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public FeeType FeeType { get; private set; }
    public decimal? FixedAmount { get; private set; }
    public decimal? PercentageRate { get; private set; }
    public decimal? MinimumFee { get; private set; }
    public decimal? MaximumFee { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public DateTimeOffset? EffectiveToUtc { get; private set; }
    public IReadOnlyCollection<FeeTier> Tiers => _tiers.AsReadOnly();

    private FeeRule()
    {
    }

    private FeeRule(
        string billerCode,
        string name,
        FeeType feeType,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId,
        DateTimeOffset? effectiveToUtc)
    {
        if (string.IsNullOrWhiteSpace(billerCode))
        {
            throw new FeesDomainException("INVALID_BILLER_CODE", "Biller code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FeesDomainException("INVALID_RULE_NAME", "Fee rule name is required.");
        }

        if (effectiveToUtc.HasValue && effectiveToUtc.Value < effectiveFromUtc)
        {
            throw new FeesDomainException("INVALID_EFFECTIVE_WINDOW", "Effective end timestamp cannot precede start timestamp.");
        }

        FeeRuleId = Guid.NewGuid();
        BillerCode = billerCode.Trim().ToUpperInvariant();
        BillerServiceId = billerServiceId;
        Name = name.Trim();
        FeeType = feeType;
        IsActive = true;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveToUtc = effectiveToUtc;
    }

    public static FeeRule CreateFixed(
        string billerCode,
        string name,
        decimal fixedAmount,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId = null,
        DateTimeOffset? effectiveToUtc = null)
    {
        var normalized = MoneyRounding.EnsureNonNegativeFee(fixedAmount, message: "Fixed fee amount cannot be negative.");
        return new FeeRule(billerCode, name, FeeType.Fixed, effectiveFromUtc, billerServiceId, effectiveToUtc)
        {
            FixedAmount = normalized
        };
    }

    public static FeeRule CreatePercentage(
        string billerCode,
        string name,
        decimal percentageRate,
        decimal? minimumFee,
        decimal? maximumFee,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId = null,
        DateTimeOffset? effectiveToUtc = null)
    {
        // Validate invariants through the strategy constructor so domain rules live in one place.
        var strategy = new PercentageFeeStrategy(percentageRate, minimumFee, maximumFee);

        return new FeeRule(billerCode, name, FeeType.Percentage, effectiveFromUtc, billerServiceId, effectiveToUtc)
        {
            PercentageRate = strategy.PercentageRate,
            MinimumFee = strategy.MinimumFee,
            MaximumFee = strategy.MaximumFee
        };
    }

    public static FeeRule CreateTiered(
        string billerCode,
        string name,
        IEnumerable<(decimal MinimumAmount, decimal? MaximumAmount, decimal FeeAmount)> tiers,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId = null,
        DateTimeOffset? effectiveToUtc = null)
    {
        ArgumentNullException.ThrowIfNull(tiers);

        var rule = new FeeRule(billerCode, name, FeeType.Tiered, effectiveFromUtc, billerServiceId, effectiveToUtc);
        var tierList = tiers.Select(t => new FeeTier(rule.FeeRuleId, t.MinimumAmount, t.MaximumAmount, t.FeeAmount)).ToList();
        if (tierList.Count == 0)
        {
            throw new FeesDomainException("EMPTY_FEE_TIERS", "Tiered fee rule requires at least one tier.");
        }

        rule._tiers.AddRange(tierList.OrderBy(t => t.MinimumAmount));
        return rule;
    }

    public bool IsEffectiveAt(DateTimeOffset utcNow) =>
        IsActive && utcNow >= EffectiveFromUtc && (!EffectiveToUtc.HasValue || utcNow <= EffectiveToUtc.Value);

    public IFeeStrategy ResolveStrategy() => FeeStrategyResolver.Resolve(this);

    public decimal CalculateStandardFee(decimal billAmount) => ResolveStrategy().Calculate(billAmount);

    public void Deactivate(DateTimeOffset deactivatedAtUtc)
    {
        IsActive = false;
        EffectiveToUtc = deactivatedAtUtc;
    }
}
