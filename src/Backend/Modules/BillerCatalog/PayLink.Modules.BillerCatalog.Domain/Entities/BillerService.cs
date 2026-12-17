namespace PayLink.Modules.BillerCatalog.Domain.Entities;

public sealed class BillerService
{
    private readonly List<BillerRequiredField> _requiredFields = [];

    private BillerService() { }

    public BillerService(Guid billerServiceId, Guid billerId, string serviceCode, string name, decimal minimumAmount, decimal maximumAmount)
        : this(billerServiceId, billerId, serviceCode, name, null, minimumAmount, maximumAmount, true, DateTime.UtcNow)
    {
    }

    public BillerService(
        Guid billerServiceId,
        Guid billerId,
        string serviceCode,
        string name,
        string? description,
        decimal minimumAmount,
        decimal maximumAmount,
        bool supportsInquiry,
        DateTime createdAtUtc)
    {
        BillerServiceId = billerServiceId;
        BillerId = billerId;
        ServiceCode = serviceCode;
        Name = name;
        Description = description;
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
        SupportsInquiry = supportsInquiry;
        Status = BillerServiceStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid BillerServiceId { get; private set; }
    public Guid BillerId { get; private set; }
    public string ServiceCode { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public decimal MinimumAmount { get; private set; }
    public decimal MaximumAmount { get; private set; }
    public bool SupportsInquiry { get; private set; } = true;
    public BillerServiceStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Biller Biller { get; private set; } = null!;
    public IReadOnlyCollection<BillerRequiredField> RequiredFields => _requiredFields;
}

public enum BillerServiceStatus { Active, Disabled }
