using PayLink.Modules.BillerCatalog.Application.Services;

namespace PayLink.Api.Endpoints;

public static class BillersEndpoints
{
    public static IEndpointRouteBuilder MapBillersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var billers = endpoints.MapGroup("/api/billers").WithTags("Billers");

        billers.MapGet("/", GetActiveBillersAsync).AllowAnonymous().WithName("GetActiveBillers");
        billers.MapGet("/{billerCode}/services", GetActiveServicesAsync).AllowAnonymous().WithName("GetActiveBillerServices");
        billers.MapGet("/{billerCode}/services/{serviceCode}", GetActiveServiceAsync).AllowAnonymous().WithName("GetActiveBillerService");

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
}
