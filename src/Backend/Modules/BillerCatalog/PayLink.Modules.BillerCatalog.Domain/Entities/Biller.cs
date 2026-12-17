namespace PayLink.Modules.BillerCatalog.Domain.Entities;

public sealed class Biller
{
    private readonly List<BillerService> _services = [];

    private Biller() { }

    public Biller(Guid billerId, string billerCode, string name, BillerCategory category, BillerProtocol protocol, DateTime createdAtUtc)
        : this(billerId, billerCode, name, category, protocol, protocol.ToString(), billerCode.ToLowerInvariant(), createdAtUtc)
    {
    }

    public Biller(
        Guid billerId,
        string billerCode,
        string name,
        BillerCategory category,
        BillerProtocol protocol,
        string integrationType,
        string adapterKey,
        DateTime createdAtUtc)
    {
        BillerId = billerId;
        BillerCode = billerCode;
        Name = name;
        Category = category;
        Protocol = protocol;
        IntegrationType = integrationType;
        AdapterKey = adapterKey;
        Status = BillerStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid BillerId { get; private set; }
    public string BillerCode { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public BillerCategory Category { get; private set; }
    public BillerProtocol Protocol { get; private set; }
    public string IntegrationType { get; private set; } = string.Empty;
    public string AdapterKey { get; private set; } = string.Empty;
    public BillerStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<BillerService> Services => _services;
}

public enum BillerCategory { Electricity, Water, MobileTopUp, Internet }
public enum BillerProtocol { RestJson, SoapXml, RestJsonAsyncCallback, BatchCsv }
public enum BillerStatus { Active, Disabled }
