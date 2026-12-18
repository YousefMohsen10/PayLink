using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence;

public sealed class AuditLogStore(ReconciliationDbContext dbContext) : IAuditLogStore
{
    public async Task AddAsync(AuditLog entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        dbContext.AuditLogs.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuditLogPage> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var source = dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            source = source.Where(x => x.EntityType == query.EntityType);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityReference))
        {
            source = source.Where(x => x.EntityReference == query.EntityReference);
        }

        if (query.ActorAccountId.HasValue)
        {
            source = source.Where(x => x.ActorAccountId == query.ActorAccountId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            source = source.Where(x => x.Action == query.Action);
        }

        if (query.FromUtc.HasValue)
        {
            var from = DateTime.SpecifyKind(query.FromUtc.Value.UtcDateTime, DateTimeKind.Utc);
            source = source.Where(x => x.OccurredAtUtc >= from);
        }

        if (query.ToUtc.HasValue)
        {
            var to = DateTime.SpecifyKind(query.ToUtc.Value.UtcDateTime, DateTimeKind.Utc);
            source = source.Where(x => x.OccurredAtUtc <= to);
        }

        var totalCount = await source.CountAsync(cancellationToken);

        var rows = await source
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.AuditLogId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(x => new AuditLogItemDto(
                x.AuditLogId,
                x.ActorAccountId,
                x.ActorRole,
                x.Action,
                x.Reason,
                x.EntityType,
                x.EntityReference,
                x.Amount,
                x.OldValues,
                x.NewValues,
                x.IpAddress,
                new DateTimeOffset(DateTime.SpecifyKind(x.OccurredAtUtc, DateTimeKind.Utc), TimeSpan.Zero)))
            .ToArray();

        return new AuditLogPage(items, query.Page, query.PageSize, totalCount);
    }
}
