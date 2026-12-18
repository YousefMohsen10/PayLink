using System.Security.Claims;
using PayLink.Modules.FraudChecks.Application.DTOs;
using PayLink.Modules.FraudChecks.Application.Services;
using PayLink.Modules.FraudChecks.Domain.Exceptions;

namespace PayLink.Api.Endpoints;

public static class FraudEndpoints
{
    public static IEndpointRouteBuilder MapFraudEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var adminGroup = endpoints.MapGroup("/api/admin/config/fraud-limits")
            .WithTags("Fraud Configuration");

        adminGroup.MapGet("/", GetFraudLimitsAsync)
            .WithName("GetFraudLimitsConfiguration");

        adminGroup.MapPut("/", UpdateFraudLimitsAsync)
            .WithName("UpdateFraudLimitsConfiguration");

        endpoints.MapPatch("/api/support/accounts/{id:guid}/block", SetAccountBlockAsync)
            .WithTags("Support Fraud Controls")
            .WithName("SetAccountBlockStatus");

        return endpoints;
    }

    public static async Task<IResult> GetFraudLimitsAsync(
        HttpContext httpContext,
        FraudAdminService adminService,
        CancellationToken cancellationToken)
    {
        if (!IsAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var config = await adminService.GetCurrentConfigurationAsync(cancellationToken);
        return Results.Ok(config);
    }

    public static async Task<IResult> UpdateFraudLimitsAsync(
        HttpContext httpContext,
        UpdateFraudLimitsRequest request,
        FraudAdminService adminService,
        CancellationToken cancellationToken)
    {
        if (!IsAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var actorId = ResolveActorId(httpContext.User);
            var actorRole = ResolveActorRole(httpContext.User, "Admin");
            var updated = await adminService.UpdateFraudLimitsAsync(request, actorId, actorRole, cancellationToken);
            return Results.Ok(updated);
        }
        catch (FraudDomainException ex)
        {
            return Results.Problem(
                title: ex.ErrorCode,
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }

    public static async Task<IResult> SetAccountBlockAsync(
        Guid id,
        HttpContext httpContext,
        AccountBlockRequest request,
        FraudAdminService adminService,
        CancellationToken cancellationToken)
    {
        if (!IsSupportOrAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var actorId = ResolveActorId(httpContext.User);
            var actorRole = ResolveActorRole(httpContext.User, "Support");
            var result = await adminService.SetManualBlockStatusAsync(id, request, actorId, actorRole, cancellationToken);
            return Results.Ok(result);
        }
        catch (FraudDomainException ex)
        {
            return Results.Problem(
                title: ex.ErrorCode,
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static bool IsAdmin(ClaimsPrincipal user) =>
        user.IsInRole("Admin") || user.IsInRole("Administrator");

    private static bool IsSupportOrAdmin(ClaimsPrincipal user) =>
        user.IsInRole("Support") || user.IsInRole("SupportEmployee") || IsAdmin(user);

    private static Guid ResolveActorId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(raw, out var parsed) ? parsed : Guid.Empty;
    }

    private static string ResolveActorRole(ClaimsPrincipal user, string fallback) =>
        user.FindFirstValue(ClaimTypes.Role) ?? fallback;
}
