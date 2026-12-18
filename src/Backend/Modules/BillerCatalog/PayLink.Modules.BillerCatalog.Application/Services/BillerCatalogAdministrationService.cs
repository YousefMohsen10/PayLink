using System.Text.Json;
using System.Text.Json.Serialization;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.Modules.BillerCatalog.Application.Abstractions;
using PayLink.Modules.BillerCatalog.Application.DTOs;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Application.Services;

public sealed class BillerCatalogAdministrationService(
    IBillerCatalogRepository repository,
    IAuditLogger? auditLogger = null,
    TimeProvider? timeProvider = null)
{
    private static readonly JsonSerializerOptions AuditSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    public async Task<IReadOnlyList<AdminBillerDetails>> GetBillersAsync(CancellationToken cancellationToken = default)
        => (await repository.GetBillersAsync(activeOnly: false, cancellationToken)).Select(ToDetails).ToList();

    public async Task<AdminBillerDetails> CreateBillerAsync(
        CreateBillerCommand command,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        ArgumentNullException.ThrowIfNull(command);
        var nowUtc = GetUtcNow();
        var biller = new Biller(Guid.NewGuid(), command.BillerCode, command.Name, command.Category, command.Protocol, command.IntegrationType, command.AdapterKey, nowUtc.UtcDateTime);
        await repository.AddBillerAsync(biller, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        var details = ToDetails(biller);
        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            "BillerCreated",
            "Biller",
            biller.BillerId.ToString(),
            $"Admin created biller '{biller.BillerCode}'.",
            null,
            details,
            nowUtc,
            cancellationToken);

        return details;
    }

    public async Task<AdminBillerDetails> UpdateBillerAsync(
        Guid billerId,
        UpdateBillerCommand command,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        ArgumentNullException.ThrowIfNull(command);
        var biller = await RequireBillerAsync(billerId, cancellationToken);
        var before = ToDetails(biller);
        var nowUtc = GetUtcNow();
        biller.Update(command.Name, command.Category, command.Protocol, command.IntegrationType, command.AdapterKey, nowUtc.UtcDateTime);
        await repository.SaveChangesAsync(cancellationToken);

        var after = ToDetails(biller);
        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            "BillerUpdated",
            "Biller",
            biller.BillerId.ToString(),
            $"Admin updated biller '{biller.BillerCode}'.",
            before,
            after,
            nowUtc,
            cancellationToken);

        return after;
    }

    public async Task<AdminBillerDetails> SetBillerEnabledAsync(
        Guid billerId,
        bool enabled,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        var biller = await RequireBillerAsync(billerId, cancellationToken);
        var beforeStatus = biller.Status;
        var nowUtc = GetUtcNow();
        if (enabled) biller.Enable(nowUtc.UtcDateTime); else biller.Disable(nowUtc.UtcDateTime);
        await repository.SaveChangesAsync(cancellationToken);

        var after = ToDetails(biller);
        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            enabled ? "BillerEnabled" : "BillerDisabled",
            "Biller",
            biller.BillerId.ToString(),
            $"Admin {(enabled ? "enabled" : "disabled")} biller '{biller.BillerCode}'.",
            new { status = beforeStatus },
            new { status = biller.Status },
            nowUtc,
            cancellationToken);

        return after;
    }

    public async Task DeleteBillerAsync(
        Guid billerId,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        var biller = await RequireBillerAsync(billerId, cancellationToken);
        if (biller.Services.Count > 0)
        {
            throw new BillerCatalogApplicationException("BILLER_HAS_SERVICES", "Delete biller services before deleting the biller.");
        }

        var before = ToDetails(biller);
        repository.RemoveBiller(biller);
        await repository.SaveChangesAsync(cancellationToken);

        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            "BillerDeleted",
            "Biller",
            biller.BillerId.ToString(),
            $"Admin deleted biller '{biller.BillerCode}'.",
            before,
            null,
            GetUtcNow(),
            cancellationToken);
    }

    public async Task<AdminBillerServiceDetails> CreateServiceAsync(
        Guid billerId,
        CreateBillerServiceCommand command,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        ArgumentNullException.ThrowIfNull(command);
        await RequireBillerAsync(billerId, cancellationToken);
        var nowUtc = GetUtcNow();
        var service = new BillerService(Guid.NewGuid(), billerId, command.ServiceCode, command.Name, command.Description, command.MinimumAmount, command.MaximumAmount, command.SupportsInquiry, nowUtc.UtcDateTime);
        await repository.AddServiceAsync(service, cancellationToken);
        var fields = (command.RequiredFields ?? []).Select(field => new BillerRequiredField(Guid.NewGuid(), service.BillerServiceId, field.FieldName, field.DisplayName, field.DataType, field.IsRequired, field.ValidationRegex, field.DisplayOrder));
        await repository.AddRequiredFieldsAsync(fields, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        var details = ToDetails(service);
        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            "BillerServiceCreated",
            "BillerService",
            service.BillerServiceId.ToString(),
            $"Admin created biller service '{service.ServiceCode}'.",
            null,
            details,
            nowUtc,
            cancellationToken);

        return details;
    }

    public async Task<AdminBillerServiceDetails> UpdateServiceAsync(
        Guid serviceId,
        UpdateBillerServiceCommand command,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        ArgumentNullException.ThrowIfNull(command);
        var service = await RequireServiceAsync(serviceId, cancellationToken);
        var before = ToDetails(service);
        service.Update(command.Name, command.Description, command.MinimumAmount, command.MaximumAmount, command.SupportsInquiry);
        await repository.SaveChangesAsync(cancellationToken);

        var after = ToDetails(service);
        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            "BillerServiceUpdated",
            "BillerService",
            service.BillerServiceId.ToString(),
            $"Admin updated biller service '{service.ServiceCode}'.",
            before,
            after,
            GetUtcNow(),
            cancellationToken);

        return after;
    }

    public async Task<AdminBillerServiceDetails> SetServiceEnabledAsync(
        Guid serviceId,
        bool enabled,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        var service = await RequireServiceAsync(serviceId, cancellationToken);
        var beforeStatus = service.Status;
        if (enabled) service.Enable(); else service.Disable();
        await repository.SaveChangesAsync(cancellationToken);

        var after = ToDetails(service);
        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            enabled ? "BillerServiceEnabled" : "BillerServiceDisabled",
            "BillerService",
            service.BillerServiceId.ToString(),
            $"Admin {(enabled ? "enabled" : "disabled")} biller service '{service.ServiceCode}'.",
            new { status = beforeStatus },
            new { status = service.Status },
            GetUtcNow(),
            cancellationToken);

        return after;
    }

    public async Task DeleteServiceAsync(
        Guid serviceId,
        CancellationToken cancellationToken = default,
        Guid? actorAccountId = null,
        string actorRole = "Admin")
    {
        var service = await RequireServiceAsync(serviceId, cancellationToken);
        var before = ToDetails(service);
        repository.RemoveService(service);
        await repository.SaveChangesAsync(cancellationToken);

        await LogAdminActionAsync(
            actorAccountId,
            actorRole,
            "BillerServiceDeleted",
            "BillerService",
            service.BillerServiceId.ToString(),
            $"Admin deleted biller service '{service.ServiceCode}'.",
            before,
            null,
            GetUtcNow(),
            cancellationToken);
    }

    private DateTimeOffset GetUtcNow()
        => (timeProvider ?? TimeProvider.System).GetUtcNow();

    private Task LogAdminActionAsync(
        Guid? actorAccountId,
        string actorRole,
        string action,
        string entityType,
        string entityReference,
        string reason,
        object? oldValue,
        object? newValue,
        DateTimeOffset occurredAtUtc,
        CancellationToken cancellationToken)
    {
        if (auditLogger is null)
        {
            return Task.CompletedTask;
        }

        return auditLogger.LogAsync(
            new AuditEntry(
                actorAccountId,
                actorRole,
                action,
                entityType,
                entityReference,
                oldValue is null ? null : JsonSerializer.Serialize(oldValue, AuditSerializerOptions),
                newValue is null ? null : JsonSerializer.Serialize(newValue, AuditSerializerOptions),
                occurredAtUtc,
                Reason: reason),
            cancellationToken);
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
