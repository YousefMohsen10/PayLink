using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.Services;

public sealed class BillerCatalogService(IBillerCatalogRepository repository) : IBillerCatalog
{
    public async Task<BillerServiceDefinition?> GetActiveServiceAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default)
    {
        var service = await repository.GetServiceAsync(billerCode, serviceCode, activeOnly: true, cancellationToken);
        return service is null ? null : ToDefinition(service);
    }

    public async Task<InputValidationResult> ValidateInputsAsync(
        string billerCode,
        string serviceCode,
        IReadOnlyDictionary<string, string> inputs,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputs);

        var service = await repository.GetServiceAsync(billerCode, serviceCode, activeOnly: true, cancellationToken);
        if (service is null)
        {
            return new InputValidationResult(false, [new InputValidationError("service", "SERVICE_NOT_FOUND", "The requested active biller service was not found.")]);
        }

        var errors = new List<InputValidationError>();
        var amountValue = inputs.FirstOrDefault(pair => string.Equals(pair.Key, "amount", StringComparison.OrdinalIgnoreCase)).Value;
        if (!decimal.TryParse(amountValue, out var amount))
        {
            errors.Add(new InputValidationError("amount", "INVALID_AMOUNT", "amount must be a valid number."));
        }
        else if (amount < service.MinimumAmount || amount > service.MaximumAmount)
        {
            errors.Add(new InputValidationError("amount", "AMOUNT_OUT_OF_RANGE", $"amount must be between {service.MinimumAmount:F2} and {service.MaximumAmount:F2}."));
        }

        foreach (var field in service.RequiredFields.OrderBy(field => field.DisplayOrder))
        {
            var value = inputs.FirstOrDefault(pair => string.Equals(pair.Key, field.FieldName, StringComparison.OrdinalIgnoreCase)).Value;
            var hasValue = !string.IsNullOrWhiteSpace(value);
            if (field.IsRequired && !hasValue)
            {
                errors.Add(new InputValidationError(field.FieldName, "REQUIRED", $"{field.DisplayName} is required."));
            }
        }

        return errors.Count == 0 ? InputValidationResult.Valid() : new InputValidationResult(false, errors);
    }

    internal static BillerServiceDefinition ToDefinition(BillerService service) => new(
        service.Biller.BillerCode,
        service.ServiceCode,
        service.MinimumAmount,
        service.MaximumAmount,
        service.RequiredFields
            .OrderBy(field => field.DisplayOrder)
            .Select(field => new RequiredInputField(field.FieldName, field.DisplayName, field.IsRequired))
            .ToList());
}
