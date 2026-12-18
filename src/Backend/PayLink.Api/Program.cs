using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text;
using System.Net.Sockets;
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
    CancellationToken cancellationToken) =>
{
    var sqlHealthy = false;
    try
    {
        using var sqlTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        sqlTimeout.CancelAfter(TimeSpan.FromSeconds(3));
        sqlHealthy = await dbContext.Database.CanConnectAsync(sqlTimeout.Token);
    }
    catch
    {
        sqlHealthy = false;
    }

    var rabbitHealthy = false;
    try
    {
        var rabbitHost = configuration["RabbitMQ:Host"] ?? "rabbitmq";
        var rabbitPort = int.TryParse(configuration["RabbitMQ:Port"], out var configuredPort)
            ? configuredPort
            : 5672;
        using var rabbitTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        rabbitTimeout.CancelAfter(TimeSpan.FromSeconds(3));
        using var rabbitClient = new TcpClient();
        await rabbitClient.ConnectAsync(rabbitHost, rabbitPort, rabbitTimeout.Token);
        rabbitHealthy = rabbitClient.Connected;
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
