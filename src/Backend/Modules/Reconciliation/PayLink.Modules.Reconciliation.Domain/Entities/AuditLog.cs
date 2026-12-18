namespace PayLink.Modules.Reconciliation.Domain.Entities;

/// <summary>
/// Immutable, append-only compliance audit record (FR-25 / NFR-5).
/// </summary>
public sealed class AuditLog
{
    private AuditLog()
    {
    }

    private AuditLog(
        Guid auditLogId,
        Guid? actorAccountId,
        string actorRole,
        string action,
        string reason,
        string entityType,
        string entityReference,
        decimal? amount,
        string? oldValues,
        string? newValues,
        string? ipAddress,
        DateTime occurredAtUtc)
    {
        AuditLogId = auditLogId;
        ActorAccountId = actorAccountId;
        ActorRole = actorRole;
        Action = action;
        Reason = reason;
        EntityType = entityType;
        EntityReference = entityReference;
        Amount = amount;
        OldValues = oldValues;
        NewValues = newValues;
        IpAddress = ipAddress;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid AuditLogId { get; private set; }
    public Guid? ActorAccountId { get; private set; }
    public string ActorRole { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string EntityReference { get; private set; } = string.Empty;
    public decimal? Amount { get; private set; }
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    public static AuditLog Create(
        Guid? actorAccountId,
        string? actorRole,
        string action,
        string reason,
        string entityType,
        string entityReference,
        DateTimeOffset occurredAtUtc,
        decimal? amount = null,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        Guid? auditLogId = null)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Audit action is required.", nameof(action));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Audit reason is required.", nameof(reason));
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new ArgumentException("Audit entity type is required.", nameof(entityType));
        }

        if (string.IsNullOrWhiteSpace(entityReference))
        {
            throw new ArgumentException("Audit entity reference is required.", nameof(entityReference));
        }

        var normalizedRole = string.IsNullOrWhiteSpace(actorRole) ? "SYSTEM" : Truncate(actorRole.Trim(), 30);
        var normalizedAmount = amount.HasValue
            ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero)
            : (decimal?)null;

        return new AuditLog(
            auditLogId is { } id && id != Guid.Empty ? id : Guid.NewGuid(),
            actorAccountId,
            normalizedRole,
            Truncate(action.Trim(), 150),
            Truncate(reason.Trim(), 500),
            Truncate(entityType.Trim(), 100),
            Truncate(entityReference.Trim(), 150),
            normalizedAmount,
            string.IsNullOrWhiteSpace(oldValues) ? null : oldValues.Trim(),
            string.IsNullOrWhiteSpace(newValues) ? null : newValues.Trim(),
            string.IsNullOrWhiteSpace(ipAddress) ? null : Truncate(ipAddress.Trim(), 45),
            DateTime.SpecifyKind(occurredAtUtc.UtcDateTime, DateTimeKind.Utc));
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}
