using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text;
using PayLink.Api;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PayLink")
    ?? throw new InvalidOperationException("ConnectionStrings:PayLink must be configured.");

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddAccountsWalletPersistence(connectionString);
builder.Services.AddBillerCatalogPersistence(connectionString);
builder.Services.AddHttpClient("rabbitmq-health", client =>
{
    client.Timeout = TimeSpan.FromSeconds(3);
});

var app = builder.Build();
app.UseExceptionHandler();
app.MapOpenApi();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider
        .GetRequiredService<AccountsWalletDbContext>()
        .Database.MigrateAsync();
    await scope.ServiceProvider
        .GetRequiredService<BillerCatalogDbContext>()
        .Database.MigrateAsync();
}

app.MapGet("/", () => Results.Ok(new { service = "PayLink API", status = "Running" }));

app.MapGet("/api/health", async (
    IConfiguration configuration,
    AccountsWalletDbContext dbContext,
    IHttpClientFactory httpClientFactory,
    CancellationToken cancellationToken) =>
{
    var sqlHealthy = false;
    try
    {
        sqlHealthy = await dbContext.Database.CanConnectAsync(cancellationToken);
    }
    catch
    {
        sqlHealthy = false;
    }

    var rabbitHealthy = false;
    try
    {
        var managementUri = configuration["RabbitMQ:ManagementUri"] ?? "http://rabbitmq:15672";
        var userName = configuration["RabbitMQ:UserName"] ?? string.Empty;
        var password = configuration["RabbitMQ:Password"] ?? string.Empty;
        var healthUri = new Uri(new Uri(managementUri.TrimEnd('/') + "/"), "api/health/checks/ready-to-serve-clients");
        using var request = new HttpRequestMessage(HttpMethod.Get, healthUri);
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{userName}:{password}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        using var response = await httpClientFactory.CreateClient("rabbitmq-health")
            .SendAsync(request, cancellationToken);
        rabbitHealthy = response.IsSuccessStatusCode;
    }
    catch
    {
        rabbitHealthy = false;
    }

    var dependencies = new
    {
        sqlServer = new { status = sqlHealthy ? "Healthy" : "Unhealthy" },
        rabbitMq = new { status = rabbitHealthy ? "Healthy" : "Unhealthy" }
    };
    var healthy = sqlHealthy && rabbitHealthy;

    return Results.Json(
        new
        {
            status = healthy ? "Healthy" : "Unhealthy",
            service = "PayLink API",
            dependencies
        },
        statusCode: healthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
});

app.Run();

public partial class Program { }
