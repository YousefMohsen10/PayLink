using PayLink.Modules.BillerCatalog.Application.Services;
using PayLink.Modules.BillerCatalog.Application.DTOs;

namespace PayLink.Api.Endpoints;

public static class BillersEndpoints
{
    public static IEndpointRouteBuilder MapBillersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var billers = endpoints.MapGroup("/api/billers").WithTags("Billers");

        billers.MapGet("/", GetActiveBillersAsync).AllowAnonymous().WithName("GetActiveBillers");
        billers.MapGet("/{billerCode}/services", GetActiveServicesAsync).AllowAnonymous().WithName("GetActiveBillerServices");
        billers.MapGet("/{billerCode}/services/{serviceCode}", GetActiveServiceAsync).AllowAnonymous().WithName("GetActiveBillerService");

        var admin = endpoints.MapGroup("/api/admin/billers").WithTags("AdminBillers");
        admin.MapGet("/", GetBillersAsync).WithName("GetBillers");
        admin.MapPost("/", CreateBillerAsync).WithName("CreateBiller");
        admin.MapPut("/{id:guid}", UpdateBillerAsync).WithName("UpdateBiller");
        admin.MapPatch("/{id:guid}/enable", EnableBillerAsync).WithName("EnableBiller");
        admin.MapPatch("/{id:guid}/disable", DisableBillerAsync).WithName("DisableBiller");
        admin.MapDelete("/{id:guid}", DeleteBillerAsync).WithName("DeleteBiller");
        admin.MapPost("/{billerId:guid}/services", CreateServiceAsync).WithName("CreateBillerService");
        admin.MapPut("/services/{id:guid}", UpdateServiceAsync).WithName("UpdateBillerService");
        admin.MapPatch("/services/{id:guid}/enable", EnableServiceAsync).WithName("EnableBillerService");
        admin.MapPatch("/services/{id:guid}/disable", DisableServiceAsync).WithName("DisableBillerService");
        admin.MapDelete("/services/{id:guid}", DeleteServiceAsync).WithName("DeleteBillerService");

        return endpoints;
    }

    public static async Task<IResult> GetActiveBillersAsync(BillerCatalogService catalog, CancellationToken cancellationToken)
        => Results.Ok(await catalog.GetActiveBillersAsync(cancellationToken));

    public static async Task<IResult> GetActiveServicesAsync(string billerCode, BillerCatalogService catalog, CancellationToken cancellationToken)
        => Results.Ok(await catalog.GetActiveServicesAsync(billerCode, cancellationToken));

    public static async Task<IResult> GetActiveServiceAsync(string billerCode, string serviceCode, BillerCatalogService catalog, CancellationToken cancellationToken)
    {
        var service = await catalog.GetActiveServiceDetailsAsync(billerCode, serviceCode, cancellationToken);
        return service is null ? Results.NotFound() : Results.Ok(service);
    }

    public static Task<IResult> GetBillersAsync(HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.GetBillersAsync(cancellationToken)));

    public static Task<IResult> CreateBillerAsync(HttpContext context, CreateBillerCommand command, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Created("/api/admin/billers", await admin.CreateBillerAsync(command, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> UpdateBillerAsync(Guid id, HttpContext context, UpdateBillerCommand command, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.UpdateBillerAsync(id, command, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> EnableBillerAsync(Guid id, HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.SetBillerEnabledAsync(id, true, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> DisableBillerAsync(Guid id, HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.SetBillerEnabledAsync(id, false, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> DeleteBillerAsync(Guid id, HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => { await admin.DeleteBillerAsync(id, cancellationToken, AuthEndpoints.ResolveAccountId(context.User)); return Results.NoContent(); });

    public static Task<IResult> CreateServiceAsync(Guid billerId, HttpContext context, CreateBillerServiceCommand command, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Created($"/api/admin/billers/services", await admin.CreateServiceAsync(billerId, command, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> UpdateServiceAsync(Guid id, HttpContext context, UpdateBillerServiceCommand command, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.UpdateServiceAsync(id, command, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> EnableServiceAsync(Guid id, HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.SetServiceEnabledAsync(id, true, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> DisableServiceAsync(Guid id, HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => Results.Ok(await admin.SetServiceEnabledAsync(id, false, cancellationToken, AuthEndpoints.ResolveAccountId(context.User))));

    public static Task<IResult> DeleteServiceAsync(Guid id, HttpContext context, BillerCatalogAdministrationService admin, CancellationToken cancellationToken)
        => RunForAdminAsync(context, async () => { await admin.DeleteServiceAsync(id, cancellationToken, AuthEndpoints.ResolveAccountId(context.User)); return Results.NoContent(); });

    private static async Task<IResult> RunForAdminAsync(HttpContext context, Func<Task<IResult>> action)
    {
        if (AuthEndpoints.ResolveAccountId(context.User) == Guid.Empty)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (!string.Equals(AuthEndpoints.ResolveRole(context.User), "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            return await action();
        }
        catch (BillerCatalogApplicationException ex)
        {
            var status = ex.Code is "BILLER_NOT_FOUND" or "SERVICE_NOT_FOUND" ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict;
            return Results.Problem(title: ex.Code, detail: ex.Message, statusCode: status);
        }
        catch (ArgumentException ex)
        {
            return Results.Problem(title: "INVALID_BILLER_REQUEST", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
