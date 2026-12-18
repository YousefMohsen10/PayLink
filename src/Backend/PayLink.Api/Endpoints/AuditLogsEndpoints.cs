using Microsoft.AspNetCore.Mvc;
using PayLink.Modules.Reconciliation.Application;
using PayLink.Modules.Reconciliation.Application.Contracts;

namespace PayLink.Api.Endpoints;

public static class AuditLogsEndpoints
{
    public static IEndpointRouteBuilder MapAuditLogsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Append-only compliance log (FR-25): only read access is exposed; no mutation routes exist.
        endpoints.MapGet("/api/audit-logs", GetAuditLogsAsync)
            .WithTags("AuditLogs")
            .WithName("GetAuditLogs");

        return endpoints;
    }

    public static async Task<IResult> GetAuditLogsAsync(
        HttpContext httpContext,
        [FromServices] AuditLogService auditLogService,
        string? entityType = null,
        string? entityReference = null,
        Guid? actorAccountId = null,
        string? action = null,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (AuthEndpoints.ResolveAccountId(httpContext.User) == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (!IsAuditViewer(AuthEndpoints.ResolveRole(httpContext.User)))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (fromUtc.HasValue && toUtc.HasValue && fromUtc.Value > toUtc.Value)
        {
            return Results.Problem(
                title: "INVALID_DATE_RANGE",
                detail: "fromUtc must be earlier than or equal to toUtc.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await auditLogService.QueryAsync(
            new AuditLogQuery(
                entityType,
                entityReference,
                actorAccountId,
                action,
                fromUtc,
                toUtc,
                page,
                pageSize),
            cancellationToken);

        return Results.Ok(result);
    }

    private static bool IsAuditViewer(string? role) =>
        string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "Administrator", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "Support", StringComparison.OrdinalIgnoreCase)
        || string.Equals(role, "SupportEmployee", StringComparison.OrdinalIgnoreCase);
}
