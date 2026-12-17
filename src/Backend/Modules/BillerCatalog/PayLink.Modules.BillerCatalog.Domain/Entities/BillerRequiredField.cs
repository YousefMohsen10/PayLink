namespace PayLink.Modules.BillerCatalog.Domain.Entities;

public sealed class BillerRequiredField
{
    private BillerRequiredField() { }

    public BillerRequiredField(Guid billerRequiredFieldId, Guid billerServiceId, string fieldName, string displayName, bool isRequired, int displayOrder)
        : this(billerRequiredFieldId, billerServiceId, fieldName, displayName, "string", isRequired, null, displayOrder)
    {
    }

    public BillerRequiredField(
        Guid billerRequiredFieldId,
        Guid billerServiceId,
        string fieldName,
        string displayName,
        string dataType,
        bool isRequired,
        string? validationRegex,
        int displayOrder)
    {
        BillerRequiredFieldId = billerRequiredFieldId;
        BillerServiceId = billerServiceId;
        FieldName = fieldName;
        DisplayName = displayName;
        DataType = dataType;
        IsRequired = isRequired;
        ValidationRegex = validationRegex;
        DisplayOrder = displayOrder;
    }

    public Guid BillerRequiredFieldId { get; private set; }
    public Guid BillerServiceId { get; private set; }
    public string FieldName { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string DataType { get; private set; } = "string";
    public bool IsRequired { get; private set; }
    public string? ValidationRegex { get; private set; }
    public int DisplayOrder { get; private set; }
    public BillerService BillerService { get; private set; } = null!;
}
