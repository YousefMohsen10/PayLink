namespace PayLink.Modules.BillerCatalog.Domain.Entities;

public sealed class BillerService
{
    private readonly List<BillerRequiredField> _requiredFields = [];

    private BillerService() { }

    public BillerService(Guid billerServiceId, Guid billerId, string serviceCode, string name, decimal minimumAmount, decimal maximumAmount)
    {
        BillerServiceId = billerServiceId;
        BillerId = billerId;
        ServiceCode = serviceCode;
        Name = name;
        MinimumAmount = minimumAmount;
        MaximumAmount = maximumAmount;
        Status = BillerServiceStatus.Active;
    }

    public Guid BillerServiceId { get; private set; }
    public Guid BillerId { get; private set; }
    public string ServiceCode { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public decimal MinimumAmount { get; private set; }
    public decimal MaximumAmount { get; private set; }
    public BillerServiceStatus Status { get; private set; }
    public Biller Biller { get; private set; } = null!;
    public IReadOnlyCollection<BillerRequiredField> RequiredFields => _requiredFields;
}

public enum BillerServiceStatus { Active, Disabled }
