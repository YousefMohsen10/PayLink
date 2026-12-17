using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Application.DTOs;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.Services;

public sealed class BillerCatalogAdministrationService(IBillerCatalogRepository repository)
{
    public async Task<IReadOnlyList<AdminBillerDetails>> GetBillersAsync(CancellationToken cancellationToken = default)
        => (await repository.GetBillersAsync(activeOnly: false, cancellationToken)).Select(ToDetails).ToList();

    public async Task<AdminBillerDetails> CreateBillerAsync(CreateBillerCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var biller = new Biller(Guid.NewGuid(), command.BillerCode, command.Name, command.Category, command.Protocol, command.IntegrationType, command.AdapterKey, DateTime.UtcNow);
        await repository.AddBillerAsync(biller, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(biller);
    }

    public async Task<AdminBillerDetails> UpdateBillerAsync(Guid billerId, UpdateBillerCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var biller = await RequireBillerAsync(billerId, cancellationToken);
        biller.Update(command.Name, command.Category, command.Protocol, command.IntegrationType, command.AdapterKey, DateTime.UtcNow);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(biller);
    }

    public async Task<AdminBillerDetails> SetBillerEnabledAsync(Guid billerId, bool enabled, CancellationToken cancellationToken = default)
    {
        var biller = await RequireBillerAsync(billerId, cancellationToken);
        if (enabled) biller.Enable(DateTime.UtcNow); else biller.Disable(DateTime.UtcNow);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(biller);
    }

    public async Task DeleteBillerAsync(Guid billerId, CancellationToken cancellationToken = default)
    {
        var biller = await RequireBillerAsync(billerId, cancellationToken);
        if (biller.Services.Count > 0)
        {
            throw new BillerCatalogApplicationException("BILLER_HAS_SERVICES", "Delete biller services before deleting the biller.");
        }

        repository.RemoveBiller(biller);
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<AdminBillerServiceDetails> CreateServiceAsync(Guid billerId, CreateBillerServiceCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await RequireBillerAsync(billerId, cancellationToken);
        var service = new BillerService(Guid.NewGuid(), billerId, command.ServiceCode, command.Name, command.Description, command.MinimumAmount, command.MaximumAmount, command.SupportsInquiry, DateTime.UtcNow);
        await repository.AddServiceAsync(service, cancellationToken);
        var fields = (command.RequiredFields ?? []).Select(field => new BillerRequiredField(Guid.NewGuid(), service.BillerServiceId, field.FieldName, field.DisplayName, field.DataType, field.IsRequired, field.ValidationRegex, field.DisplayOrder));
        await repository.AddRequiredFieldsAsync(fields, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(service);
    }

    public async Task<AdminBillerServiceDetails> UpdateServiceAsync(Guid serviceId, UpdateBillerServiceCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var service = await RequireServiceAsync(serviceId, cancellationToken);
        service.Update(command.Name, command.Description, command.MinimumAmount, command.MaximumAmount, command.SupportsInquiry);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(service);
    }

    public async Task<AdminBillerServiceDetails> SetServiceEnabledAsync(Guid serviceId, bool enabled, CancellationToken cancellationToken = default)
    {
        var service = await RequireServiceAsync(serviceId, cancellationToken);
        if (enabled) service.Enable(); else service.Disable();
        await repository.SaveChangesAsync(cancellationToken);
        return ToDetails(service);
    }

    public async Task DeleteServiceAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        repository.RemoveService(await RequireServiceAsync(serviceId, cancellationToken));
        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Biller> RequireBillerAsync(Guid billerId, CancellationToken cancellationToken)
        => await repository.GetBillerAsync(billerId, cancellationToken) ?? throw new BillerCatalogApplicationException("BILLER_NOT_FOUND", "Biller was not found.");

    private async Task<BillerService> RequireServiceAsync(Guid serviceId, CancellationToken cancellationToken)
        => await repository.GetServiceAsync(serviceId, cancellationToken) ?? throw new BillerCatalogApplicationException("SERVICE_NOT_FOUND", "Biller service was not found.");

    private static AdminBillerDetails ToDetails(Biller biller) => new(biller.BillerId, biller.BillerCode, biller.Name, biller.Category, biller.Protocol, biller.IntegrationType, biller.AdapterKey, biller.Status);
    private static AdminBillerServiceDetails ToDetails(BillerService service) => new(service.BillerServiceId, service.BillerId, service.ServiceCode, service.Name, service.Description, service.MinimumAmount, service.MaximumAmount, service.SupportsInquiry, service.Status);
}

public sealed class BillerCatalogApplicationException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
