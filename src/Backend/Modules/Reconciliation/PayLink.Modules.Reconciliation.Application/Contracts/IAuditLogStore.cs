using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application.Contracts;

public interface IAuditLogStore
{
    Task AddAsync(AuditLog entry, CancellationToken cancellationToken = default);
    Task<AuditLogPage> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default);
}

public sealed record AuditLogQuery(
    string? EntityType = null,
    string? EntityReference = null,
    Guid? ActorAccountId = null,
    string? Action = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    int Page = 1,
    int PageSize = 50);

public sealed record AuditLogItemDto(
    Guid AuditLogId,
    Guid? ActorAccountId,
    string ActorRole,
    string Action,
    string Reason,
    string EntityType,
    string EntityReference,
    decimal? Amount,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    DateTimeOffset OccurredAtUtc);

public sealed record AuditLogPage(
    IReadOnlyList<AuditLogItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);
