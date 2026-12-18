using System.Globalization;
using System.Text.Json;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Application;

/// <summary>
/// Persists and queries immutable compliance audit records (FR-25 / NFR-5).
/// </summary>
public sealed class AuditLogService(IAuditLogStore store) : IAuditLogger
{
    public Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var reason = ResolveReason(entry);
        var amount = entry.Amount ?? TryExtractAmount(entry.NewValue) ?? TryExtractAmount(entry.OldValue);

        var record = AuditLog.Create(
            entry.ActorId,
            entry.ActorRole,
            entry.Action,
            reason,
            entry.EntityType,
            entry.EntityId,
            entry.OccurredAtUtc,
            amount,
            entry.OldValue,
            entry.NewValue,
            entry.IpAddress);

        return store.AddAsync(record, cancellationToken);
    }

    public Task<AuditLogPage> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);

        return store.QueryAsync(
            query with
            {
                EntityType = NormalizeFilter(query.EntityType),
                EntityReference = NormalizeFilter(query.EntityReference),
                Action = NormalizeFilter(query.Action),
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);
    }

    private static string ResolveReason(AuditEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(entry.Reason))
        {
            return entry.Reason.Trim();
        }

        var extracted = TryExtractString(entry.NewValue, "reason")
            ?? TryExtractString(entry.NewValue, "reviewNote");

        return !string.IsNullOrWhiteSpace(extracted)
            ? extracted.Trim()
            : $"{entry.Action} on {entry.EntityType} ({entry.EntityId})";
    }

    private static string? TryExtractString(string? json, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(json) || json.TrimStart().FirstOrDefault() != '{')
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                TryGetPropertyCaseInsensitive(document.RootElement, propertyName, out var prop) &&
                prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }
        }
        catch (JsonException)
        {
            // Non-JSON payload; ignore.
        }

        return null;
    }

    private static decimal? TryExtractAmount(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.TrimStart().FirstOrDefault() != '{')
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var name in new[] { "amount", "totalAmount", "releasedAmount" })
            {
                if (!TryGetPropertyCaseInsensitive(document.RootElement, name, out var prop))
                {
                    continue;
                }

                if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out var numeric))
                {
                    return numeric;
                }

                if (prop.ValueKind == JsonValueKind.String &&
                    decimal.TryParse(prop.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
                {
                    return parsed;
                }
            }
        }
        catch (JsonException)
        {
            // Non-JSON payload; ignore.
        }

        return null;
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement root, string name, out JsonElement value)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? NormalizeFilter(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
