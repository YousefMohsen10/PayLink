using PayLink.Modules.FeesCommissions.Domain.Exceptions;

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
        if (string.IsNullOrWhiteSpace(billerCode))
        {
            throw new FeesDomainException("INVALID_BILLER_CODE", "Biller code is required for a promotion.");
        }

        if (string.IsNullOrWhiteSpace(promotionCode))
        {
            throw new FeesDomainException("INVALID_PROMOTION_CODE", "Promotion code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FeesDomainException("INVALID_PROMOTION_NAME", "Promotion name is required.");
        }

        if (feeOverrideAmount < 0m)
        {
            throw new FeesDomainException("INVALID_FEE_AMOUNT", "Promotion fee override amount cannot be negative.");
        }

        if (endsAtUtc <= startsAtUtc)
        {
            throw new FeesDomainException("INVALID_PROMOTION_WINDOW", "Promotion end timestamp must be strictly after start timestamp.");
        }

        PromotionId = Guid.NewGuid();
        BillerCode = billerCode.Trim().ToUpperInvariant();
        BillerId = billerId;
        PromotionCode = promotionCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        FeeOverrideAmount = decimal.Round(feeOverrideAmount, 2, MidpointRounding.AwayFromZero);
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        IsActive = isActive;
    }

    public bool IsActiveAt(DateTimeOffset utcNow) =>
        IsActive && utcNow >= StartsAtUtc && utcNow <= EndsAtUtc;

    public bool OverlapsWith(Promotion other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return IsActive && other.IsActive && StartsAtUtc <= other.EndsAtUtc && other.StartsAtUtc <= EndsAtUtc;
    }

    public decimal ApplyOverride(decimal standardFee) =>
        FeeOverrideAmount <= standardFee ? FeeOverrideAmount : standardFee;

    public void Deactivate()
    {
        IsActive = false;
    }
}
