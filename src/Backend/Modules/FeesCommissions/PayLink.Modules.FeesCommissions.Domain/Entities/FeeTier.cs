namespace PayLink.Modules.FeesCommissions.Domain.Entities;

public sealed class FeeTier
{
    public Guid FeeTierId { get; private set; }
    public Guid FeeRuleId { get; private set; }
    public decimal MinimumAmount { get; private set; }
    public decimal? MaximumAmount { get; private set; }
    public decimal FeeAmount { get; private set; }
    public decimal? PercentageRate { get; private set; }

    private FeeTier()
    {
    }

    public FeeTier(
        Guid feeRuleId,
        decimal minimumAmount,
        decimal? maximumAmount,
        decimal feeAmount,
        decimal? percentageRate = null)
    {
        FeeTierId = Guid.NewGuid();
        FeeRuleId = feeRuleId;
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
        FeeAmount = feeAmount;
        PercentageRate = percentageRate;
    }

    public bool Matches(decimal billAmount) => throw new NotImplementedException();
}
