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
        BillerCatalogGuard.NotEmpty(billerServiceId, nameof(billerServiceId));
        BillerCatalogGuard.NotEmpty(billerId, nameof(billerId));
        BillerCatalogGuard.NotBlank(serviceCode, nameof(serviceCode));
        BillerCatalogGuard.NotBlank(name, nameof(name));
        BillerCatalogGuard.AmountRange(minimumAmount, maximumAmount);

        BillerServiceId = billerServiceId;
        BillerId = billerId;
        ServiceCode = serviceCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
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

    public void Update(string name, string? description, decimal minimumAmount, decimal maximumAmount, bool supportsInquiry)
    {
        BillerCatalogGuard.NotBlank(name, nameof(name));
        BillerCatalogGuard.AmountRange(minimumAmount, maximumAmount);

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
        SupportsInquiry = supportsInquiry;
    }

    public void Enable() => Status = BillerServiceStatus.Active;

    public void Disable() => Status = BillerServiceStatus.Disabled;

    public void AddRequiredField(BillerRequiredField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (field.BillerServiceId != BillerServiceId)
        {
            throw new ArgumentException("Required field must belong to this service.", nameof(field));
        }

        _requiredFields.Add(field);
    }
}

public enum BillerServiceStatus { Active, Disabled }
