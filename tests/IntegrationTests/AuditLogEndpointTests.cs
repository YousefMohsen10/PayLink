using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using PayLink.Api.Endpoints;
using PayLink.BuildingBlocks.Application.Contracts.Auditing;
using PayLink.Modules.Reconciliation.Application;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Domain.Entities;
using PayLink.Modules.Reconciliation.Infrastructure.Persistence;
using Xunit;

namespace PayLink.IntegrationTests;

public sealed class AuditLogEndpointTests
{
    [Fact]
    public async Task Audit_log_endpoint_enforces_authentication_and_rbac()
    {
        var service = new AuditLogService(new InMemoryAuditLogStore());

        var anonymous = await AuditLogsEndpoints.GetAuditLogsAsync(new DefaultHttpContext(), service);
        Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<StatusCodeHttpResult>(anonymous).StatusCode);

        var customer = await AuditLogsEndpoints.GetAuditLogsAsync(CreateContext(Guid.NewGuid(), "Customer"), service);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeHttpResult>(customer).StatusCode);

        var agent = await AuditLogsEndpoints.GetAuditLogsAsync(CreateContext(Guid.NewGuid(), "Agent"), service);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<StatusCodeHttpResult>(agent).StatusCode);

        var admin = await AuditLogsEndpoints.GetAuditLogsAsync(CreateContext(Guid.NewGuid(), "Admin"), service);
        Assert.IsType<Ok<AuditLogPage>>(admin);

        var support = await AuditLogsEndpoints.GetAuditLogsAsync(CreateContext(Guid.NewGuid(), "Support"), service);
        Assert.IsType<Ok<AuditLogPage>>(support);
    }

    [Fact]
    public async Task Audit_log_endpoint_returns_recorded_entries_with_filters_and_rejects_invalid_dates()
    {
        var store = new InMemoryAuditLogStore();
        var service = new AuditLogService(store);
        var actorId = Guid.NewGuid();
        var occurredAt = new DateTimeOffset(2026, 12, 18, 11, 0, 0, TimeSpan.Zero);

        await service.LogAsync(new AuditEntry(
            actorId,
            "Admin",
            "BillerDisabled",
            "Biller",
            "ElectroCo",
            "{\"status\":\"Active\"}",
            "{\"status\":\"Disabled\"}",
            occurredAt,
            Reason: "Scheduled maintenance window"));

        await service.LogAsync(new AuditEntry(
            actorId,
            "SYSTEM",
            "WalletHoldPlaced",
            "Wallet",
            "W-99",
            null,
            "{\"amount\":150.00}",
            occurredAt.AddMinutes(5),
            Reason: "Hold for payment",
            Amount: 150.00m));

        var invalidRange = await AuditLogsEndpoints.GetAuditLogsAsync(
            CreateContext(actorId, "Admin"),
            service,
            fromUtc: occurredAt.AddHours(1),
            toUtc: occurredAt);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ProblemHttpResult>(invalidRange).StatusCode);

        var response = await AuditLogsEndpoints.GetAuditLogsAsync(
            CreateContext(actorId, "Support"),
            service,
            entityType: "Biller",
            entityReference: "ElectroCo");

        var ok = Assert.IsType<Ok<AuditLogPage>>(response);
        Assert.NotNull(ok.Value);
        Assert.Equal(1, ok.Value.TotalCount);
        var item = Assert.Single(ok.Value.Items);
        Assert.Equal("BillerDisabled", item.Action);
        Assert.Equal("Scheduled maintenance window", item.Reason);
        Assert.Equal("{\"status\":\"Active\"}", item.OldValues);
        Assert.Equal("{\"status\":\"Disabled\"}", item.NewValues);
    }

    [Fact]
    public void Audit_log_routes_expose_only_read_endpoint_and_no_mutation_endpoints()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddReconciliationPersistence("Server=localhost;Database=PayLinkTests;Trusted_Connection=True");
        var app = builder.Build();
        app.MapAuditLogsEndpoints();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(ep => ep.RoutePattern.RawText?.Contains("audit-logs", StringComparison.OrdinalIgnoreCase) == true)
            .ToArray();

        var endpoint = Assert.Single(routes);
        var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [];
        Assert.Equal(["GET"], methods);
    }

    private static DefaultHttpContext CreateContext(Guid accountId, string role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "Bearer");

        return new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
    }

    private sealed class InMemoryAuditLogStore : IAuditLogStore
    {
        private readonly List<AuditLog> _entries = [];

        public Task AddAsync(AuditLog entry, CancellationToken cancellationToken = default)
        {
            _entries.Add(entry);
            return Task.CompletedTask;
        }

        public Task<AuditLogPage> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
        {
            IEnumerable<AuditLog> filtered = _entries;
            if (!string.IsNullOrWhiteSpace(query.EntityType))
                filtered = filtered.Where(x => x.EntityType == query.EntityType);
            if (!string.IsNullOrWhiteSpace(query.EntityReference))
                filtered = filtered.Where(x => x.EntityReference == query.EntityReference);
            if (query.ActorAccountId.HasValue)
                filtered = filtered.Where(x => x.ActorAccountId == query.ActorAccountId.Value);
            if (!string.IsNullOrWhiteSpace(query.Action))
                filtered = filtered.Where(x => x.Action == query.Action);

            var items = filtered
                .OrderByDescending(x => x.OccurredAtUtc)
                .Select(x => new AuditLogItemDto(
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
                    new DateTimeOffset(x.OccurredAtUtc, TimeSpan.Zero)))
                .ToArray();

            var paged = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();
            return Task.FromResult(new AuditLogPage(paged, query.Page, query.PageSize, items.Length));
        }
    }
}
