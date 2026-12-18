using PayLink.Modules.Reconciliation.Application;

namespace PayLink.Api.Endpoints;

public static class ReconciliationEndpoints
{
    public static IEndpointRouteBuilder MapReconciliationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/reconciliation");

        group.MapPost("/{billerCode}/{businessDate}", async (
            string billerCode,
            DateOnly businessDate,
            HttpRequest request,
            ReconciliationService service,
            CancellationToken cancellationToken) =>
        {
            if (!request.HasFormContentType) return Results.BadRequest(new { error = "Expected multipart/form-data with a settlement file." });
            var form = await request.ReadFormAsync(cancellationToken);
            var file = form.Files.GetFile("file");
            if (file is null || file.Length == 0) return Results.BadRequest(new { error = "A non-empty file field is required." });

            await using var stream = file.OpenReadStream();
            var complete = bool.TryParse(form["isCompleteSettlementFile"], out var isComplete) && isComplete;
            var report = await service.IngestAsync(stream, file.FileName, billerCode, businessDate, complete, cancellationToken);
            return Results.Ok(report);
        }).DisableAntiforgery();

        group.MapGet("/reports/{businessDate}", async (DateOnly businessDate, ReconciliationService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.GetReportsAsync(businessDate, cancellationToken)));

        endpoints.MapGet("/api/reports/daily-totals/{businessDate}", async (
            DateOnly businessDate,
            string? billerCode,
            ReconciliationService service,
            CancellationToken cancellationToken) =>
            Results.Ok(await service.GetDailyTotalsAsync(businessDate, billerCode, cancellationToken)));

        return endpoints;
    }
}
