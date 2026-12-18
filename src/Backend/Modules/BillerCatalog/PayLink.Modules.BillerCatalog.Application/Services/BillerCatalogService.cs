using PayLink.BuildingBlocks.Application.Contracts.BillerCatalog;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Application.DTOs;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.Services;

public sealed class BillerCatalogService(IBillerCatalogRepository repository) : IBillerCatalog
{
    public async Task<IReadOnlyList<BillerListItem>> GetActiveBillersAsync(CancellationToken cancellationToken = default)
    {
        var billers = await repository.GetBillersAsync(activeOnly: true, cancellationToken);
        return billers.Select(biller => new BillerListItem(
            biller.BillerId,
            biller.BillerCode,
            biller.Name,
            biller.Category,
            biller.Services.Any(service => service.Status == BillerServiceStatus.Active))).ToList();
    }

    public async Task<IReadOnlyList<BillerServiceListItem>> GetActiveServicesAsync(string billerCode, CancellationToken cancellationToken = default)
    {
        var services = await repository.GetServicesAsync(billerCode, activeOnly: true, cancellationToken);
        return services.Select(service => new BillerServiceListItem(
            service.BillerServiceId,
            service.ServiceCode,
            service.Name,
            service.Description,
            service.MinimumAmount,
            service.MaximumAmount,
            service.SupportsInquiry)).ToList();
    }

    public async Task<BillerServiceDetails?> GetActiveServiceDetailsAsync(string billerCode, string serviceCode, CancellationToken cancellationToken = default)
    {
        var service = await repository.GetServiceAsync(billerCode, serviceCode, activeOnly: true, cancellationToken);
        return service is null ? null : new BillerServiceDetails(ToDefinition(service), service.SupportsInquiry, service.Description);
    }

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
        if (amountValue is not null)
        {
            if (!decimal.TryParse(amountValue, out var amount))
            {
                errors.Add(new InputValidationError("amount", "INVALID_AMOUNT", "amount must be a valid number."));
            }
            else if (amount < service.MinimumAmount || amount > service.MaximumAmount)
            {
                errors.Add(new InputValidationError("amount", "AMOUNT_OUT_OF_RANGE", $"amount must be between {service.MinimumAmount:F2} and {service.MaximumAmount:F2}."));
            }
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
