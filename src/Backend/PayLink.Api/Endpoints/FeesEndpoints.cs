using System.Security.Claims;
using PayLink.Modules.FeesCommissions.Application.DTOs;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Domain.Exceptions;

namespace PayLink.Api.Endpoints;

public static class FeesEndpoints
{
    public static IEndpointRouteBuilder MapFeesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/config/fees")
            .WithTags("Fees Configuration");

        group.MapGet("/", GetCurrentFeesAsync)
            .WithName("GetFeeConfiguration");

        group.MapPut("/", UpdateFeesAsync)
            .WithName("UpdateFeeConfiguration");

        return endpoints;
    }

    public static async Task<IResult> GetCurrentFeesAsync(
        HttpContext httpContext,
        FeeAdminConfigurationService adminService,
        CancellationToken cancellationToken)
    {
        if (!IsAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var snapshot = await adminService.GetCurrentConfigurationAsync(cancellationToken);
        return Results.Ok(snapshot);
    }

    public static async Task<IResult> UpdateFeesAsync(
        HttpContext httpContext,
        UpdateFeeConfigRequest request,
        FeeAdminConfigurationService adminService,
        CancellationToken cancellationToken)
    {
        if (!IsAdmin(httpContext.User))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var actorId = ResolveActorId(httpContext.User);
            var actorRole = ResolveActorRole(httpContext.User);
            var snapshot = await adminService.UpdateConfigurationAsync(request, actorId, actorRole, cancellationToken);
            return Results.Ok(snapshot);
        }
        catch (FeesDomainException ex)
        {
            return Results.Problem(
                title: ex.ErrorCode,
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static bool IsAdmin(ClaimsPrincipal user) =>
        user.IsInRole("Admin") || user.IsInRole("Administrator");

    private static Guid ResolveActorId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(raw, out var parsed) ? parsed : Guid.Empty;
    }

    private static string ResolveActorRole(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role) ?? "Admin";
}
