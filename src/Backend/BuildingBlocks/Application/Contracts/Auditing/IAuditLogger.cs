namespace PayLink.BuildingBlocks.Application.Contracts.Auditing;

/// <summary>
/// Public contract for writing an immutable audit record. AuditLog owns persistence and querying.
/// </summary>
public interface IAuditLogger
{
    Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}

public sealed record AuditEntry(
    Guid? ActorId,
    string ActorRole,
    string Action,
    string EntityType,
    string EntityId,
    string? OldValue,
    string? NewValue,
    DateTimeOffset OccurredAtUtc,
    string? Reason = null,
    decimal? Amount = null,
    string? IpAddress = null);
