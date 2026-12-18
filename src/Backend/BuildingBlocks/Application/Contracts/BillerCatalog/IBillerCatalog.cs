namespace PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;

/// <summary>
/// Public read and validation contract for the active biller catalogue.
/// BillerCatalog owns configuration persistence and administration.
/// </summary>
public interface IBillerCatalog
{
    Task<BillerServiceDefinition?> GetActiveServiceAsync(
        string billerCode,
        string serviceCode,
        CancellationToken cancellationToken = default);

    Task<InputValidationResult> ValidateInputsAsync(
        string billerCode,
        string serviceCode,
        IReadOnlyDictionary<string, string> inputs,
        CancellationToken cancellationToken = default);
}

public sealed record BillerServiceDefinition(
    string BillerCode,
    string ServiceCode,
    decimal MinimumAmount,
    decimal MaximumAmount,
    IReadOnlyList<RequiredInputField> RequiredInputs);

public sealed record RequiredInputField(string Name, string DisplayName, bool IsRequired);

public sealed record InputValidationResult(bool IsValid, IReadOnlyList<InputValidationError> Errors)
{
    public static InputValidationResult Valid() => new(true, []);
}

public sealed record InputValidationError(string Field, string Code, string Message);
