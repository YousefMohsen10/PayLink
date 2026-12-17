using PayLink.Modules.FeesCommissions.Domain.Enums;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;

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
        if (fixedAmount < 0m)
        {
            throw new FeesDomainException("INVALID_FEE_AMOUNT", "Fixed fee amount cannot be negative.");
        }

        var rule = new FeeRule(billerCode, name, FeeType.Fixed, effectiveFromUtc, billerServiceId, effectiveToUtc)
        {
            FixedAmount = decimal.Round(fixedAmount, 2, MidpointRounding.AwayFromZero)
        };
        return rule;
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
        if (percentageRate < 0m || percentageRate > 1m)
        {
            throw new FeesDomainException("INVALID_FEE_RATE", "Percentage rate must be between 0 and 1.");
        }

        if (minimumFee.HasValue && minimumFee.Value < 0m)
        {
            throw new FeesDomainException("INVALID_FEE_AMOUNT", "Minimum fee cannot be negative.");
        }

        if (maximumFee.HasValue && maximumFee.Value < 0m)
        {
            throw new FeesDomainException("INVALID_FEE_AMOUNT", "Maximum fee cannot be negative.");
        }

        if (minimumFee.HasValue && maximumFee.HasValue && minimumFee.Value > maximumFee.Value)
        {
            throw new FeesDomainException("INVALID_FEE_BOUNDS", "Minimum fee cannot exceed maximum fee.");
        }

        return new FeeRule(billerCode, name, FeeType.Percentage, effectiveFromUtc, billerServiceId, effectiveToUtc)
        {
            PercentageRate = percentageRate,
            MinimumFee = minimumFee.HasValue ? decimal.Round(minimumFee.Value, 2, MidpointRounding.AwayFromZero) : null,
            MaximumFee = maximumFee.HasValue ? decimal.Round(maximumFee.Value, 2, MidpointRounding.AwayFromZero) : null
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

    public decimal CalculateStandardFee(decimal billAmount)
    {
        if (billAmount <= 0m)
        {
            throw new FeesDomainException("INVALID_BILL_AMOUNT", "Bill amount must be greater than zero.");
        }

        switch (FeeType)
        {
            case FeeType.Fixed:
                return decimal.Round(FixedAmount ?? 0m, 2, MidpointRounding.AwayFromZero);

            case FeeType.Percentage:
                var calculated = decimal.Round(billAmount * (PercentageRate ?? 0m), 2, MidpointRounding.AwayFromZero);
                if (MinimumFee.HasValue && calculated < MinimumFee.Value)
                {
                    calculated = MinimumFee.Value;
                }

                if (MaximumFee.HasValue && calculated > MaximumFee.Value)
                {
                    calculated = MaximumFee.Value;
                }

                return decimal.Round(calculated, 2, MidpointRounding.AwayFromZero);

            case FeeType.Tiered:
                var tier = _tiers.FirstOrDefault(t => t.Matches(billAmount))
                    ?? throw new FeesDomainException("NO_MATCHING_FEE_TIER", $"No fee tier matched bill amount {billAmount:F2} EGP for biller {BillerCode}.");
                return decimal.Round(tier.FeeAmount, 2, MidpointRounding.AwayFromZero);

            default:
                throw new FeesDomainException("UNSUPPORTED_FEE_TYPE", $"Unsupported fee type '{FeeType}'.");
        }
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc)
    {
        IsActive = false;
        EffectiveToUtc = deactivatedAtUtc;
    }
}
