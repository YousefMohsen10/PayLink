namespace PayLink.Modules.FeesCommissions.Domain.Entities;

public sealed class Promotion
{
    public Guid PromotionId { get; private set; }
    public string BillerCode { get; private set; } = string.Empty;
    public Guid? BillerId { get; private set; }
    public string PromotionCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal FeeOverrideAmount { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset EndsAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    private Promotion()
    {
    }

    public Promotion(
        string billerCode,
        string promotionCode,
        string name,
        decimal feeOverrideAmount,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        bool isActive = true,
        Guid? billerId = null)
    {
        throw new NotImplementedException();
    }

    public bool IsActiveAt(DateTimeOffset utcNow) => throw new NotImplementedException();

    public bool OverlapsWith(Promotion other) => throw new NotImplementedException();

    public decimal ApplyOverride(decimal standardFee) => throw new NotImplementedException();
}
