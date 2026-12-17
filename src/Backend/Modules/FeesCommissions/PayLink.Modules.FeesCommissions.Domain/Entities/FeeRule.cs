using PayLink.Modules.FeesCommissions.Domain.Enums;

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

    public static FeeRule CreateFixed(
        string billerCode,
        string name,
        decimal fixedAmount,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId = null,
        DateTimeOffset? effectiveToUtc = null)
        => throw new NotImplementedException();

    public static FeeRule CreatePercentage(
        string billerCode,
        string name,
        decimal percentageRate,
        decimal? minimumFee,
        decimal? maximumFee,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId = null,
        DateTimeOffset? effectiveToUtc = null)
        => throw new NotImplementedException();

    public static FeeRule CreateTiered(
        string billerCode,
        string name,
        IEnumerable<(decimal MinimumAmount, decimal? MaximumAmount, decimal FeeAmount)> tiers,
        DateTimeOffset effectiveFromUtc,
        Guid? billerServiceId = null,
        DateTimeOffset? effectiveToUtc = null)
        => throw new NotImplementedException();

    public bool IsEffectiveAt(DateTimeOffset utcNow) => throw new NotImplementedException();

    public decimal CalculateStandardFee(decimal billAmount) => throw new NotImplementedException();
}
