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
        BillerCatalogGuard.NotEmpty(billerId, nameof(billerId));
        BillerCatalogGuard.NotBlank(billerCode, nameof(billerCode));
        BillerCatalogGuard.NotBlank(name, nameof(name));
        BillerCatalogGuard.NotBlank(integrationType, nameof(integrationType));
        BillerCatalogGuard.NotBlank(adapterKey, nameof(adapterKey));

        BillerId = billerId;
        BillerCode = billerCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        Category = category;
        Protocol = protocol;
        IntegrationType = integrationType.Trim();
        AdapterKey = adapterKey.Trim();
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

    public void Update(string name, BillerCategory category, BillerProtocol protocol, string integrationType, string adapterKey, DateTime utcNow)
    {
        BillerCatalogGuard.NotBlank(name, nameof(name));
        BillerCatalogGuard.NotBlank(integrationType, nameof(integrationType));
        BillerCatalogGuard.NotBlank(adapterKey, nameof(adapterKey));

        Name = name.Trim();
        Category = category;
        Protocol = protocol;
        IntegrationType = integrationType.Trim();
        AdapterKey = adapterKey.Trim();
        UpdatedAtUtc = utcNow;
    }

    public void Enable(DateTime utcNow) => SetStatus(BillerStatus.Active, utcNow);

    public void Disable(DateTime utcNow) => SetStatus(BillerStatus.Disabled, utcNow);

    private void SetStatus(BillerStatus status, DateTime utcNow)
    {
        Status = status;
        UpdatedAtUtc = utcNow;
    }
}

public enum BillerCategory { Electricity, Water, MobileTopUp, Internet }
public enum BillerProtocol { RestJson, SoapXml, RestJsonAsyncCallback, BatchCsv }
public enum BillerStatus { Active, Disabled }

internal static class BillerCatalogGuard
{
    public static void NotEmpty(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException($"{parameterName} must not be empty.", parameterName);
        }
    }

    public static void NotBlank(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{parameterName} is required.", parameterName);
        }
    }

    public static void AmountRange(decimal minimumAmount, decimal maximumAmount)
    {
        if (minimumAmount <= 0m || maximumAmount < minimumAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumAmount), "Amounts must be positive and maximumAmount must be at least minimumAmount.");
        }
    }
}
