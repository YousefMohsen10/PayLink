using System.Text;
using System.Net.Sockets;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PayLink.Api;
using PayLink.Api.Endpoints;
using PayLink.Api.Integrations;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence.Seed;
using PayLink.Modules.AccountsWallet.Infrastructure.Security;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence.Seed;
using PayLink.Modules.BillerIntegration.Infrastructure.Persistence;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence.Seed;
using PayLink.Modules.FraudChecks.Infrastructure.Persistence;
using PayLink.Modules.FraudChecks.Infrastructure.Persistence.Seed;
using PayLink.Modules.Notifications.Infrastructure.Persistence;
using PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Infrastructure.Persistence;
using PayLink.Modules.Notifications.Infrastructure.Persistence;
using PayLink.Modules.Reconciliation.Application.Events;
using PayLink.BuildingBlocks.Application.Contracts.Events;
using PayLink.BuildingBlocks.Infrastructure.Events;

var builder = WebApplication.CreateBuilder(args);
var consumerRole = builder.Configuration["PAYLINK_CONSUMER"];

var connectionString = builder.Configuration.GetConnectionString("PayLink")
    ?? throw new InvalidOperationException("ConnectionStrings:PayLink must be configured.");

var notificationProviderEndpoint = new Uri(
    builder.Configuration["Notifications:ProviderEndpoint"] ?? "http://localhost:5104/messages");

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
builder.Services.AddProblemDetails();
builder.Services.AddAccountsWalletModule(builder.Configuration, connectionString);
builder.Services.AddBillerCatalogPersistence(connectionString);
builder.Services.AddBillerIntegrationModule(builder.Configuration, connectionString);
builder.Services.AddFeesCommissionsModule(connectionString);
builder.Services.AddFraudChecksModule(connectionString);
builder.Services.AddPaymentProcessingModule(connectionString);
builder.Services.AddNotificationsModule(connectionString, notificationProviderEndpoint);
builder.Services.AddReconciliationPersistence(connectionString);
builder.Services.AddScoped<IReconciliationPaymentGateway, PaymentProcessingReconciliationGateway>();

if (!string.Equals(consumerRole, "Reconciliation", StringComparison.OrdinalIgnoreCase))
{
    var notificationEndpoint = builder.Configuration["Notifications:ProviderEndpoint"]
        ?? "http://sms-gateway:8080/api/notifications";
    builder.Services.AddNotificationsModule(connectionString, new Uri(notificationEndpoint));
}
if (string.Equals(consumerRole, "Reconciliation", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddScoped<IIntegrationEventHandler, ReconciliationPaymentEventConsumer>();

builder.Services.AddRabbitMqIntegrationEvents(builder.Configuration);
if (string.Equals(consumerRole, "Notifications", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddRabbitMqConsumer("paylink.notifications");
else if (string.Equals(consumerRole, "Reconciliation", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddRabbitMqConsumer("paylink.reconciliation");

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;

    var accountsWalletDb = services.GetRequiredService<AccountsWalletDbContext>();
    var billerCatalogDb = services.GetRequiredService<BillerCatalogDbContext>();
    var billerIntegrationDb = services.GetRequiredService<BillerIntegrationDbContext>();
    var feesCommissionsDb = services.GetRequiredService<FeesCommissionsDbContext>();
    var fraudChecksDb = services.GetRequiredService<FraudChecksDbContext>();
    var paymentProcessingDb = services.GetRequiredService<PaymentProcessingDbContext>();
    var notificationsDb = services.GetRequiredService<NotificationsDbContext>();
    var reconciliationDb = services.GetRequiredService<ReconciliationDbContext>();

    await accountsWalletDb.Database.MigrateAsync();
    await billerCatalogDb.Database.MigrateAsync();
    await billerIntegrationDb.Database.MigrateAsync();
    await feesCommissionsDb.Database.MigrateAsync();
    await fraudChecksDb.Database.MigrateAsync();
    await paymentProcessingDb.Database.MigrateAsync();
    await notificationsDb.Database.MigrateAsync();
    await reconciliationDb.Database.MigrateAsync();

    // Only the API instance owns development seeding. The dedicated consumer
    // instances share this database and must not race to insert the same seed rows.
    if (string.IsNullOrWhiteSpace(consumerRole))
    {
        var passwordHasher = services.GetRequiredService<IPasswordHasher>();
        var seedPassword = builder.Configuration["DevelopmentSeedPassword"] ?? "PayLink-LocalOnly-2026!";
        await AccountsWalletSeeder.SeedAsync(
            accountsWalletDb,
            _ => passwordHasher.Hash(seedPassword));
        await BillerCatalogSeeder.SeedAsync(billerCatalogDb);
        await FeesCommissionsSeeder.SeedAsync(feesCommissionsDb);
        await FraudChecksSeeder.SeedAsync(fraudChecksDb);
    }
}

app.MapGet("/", () => Results.Ok(new { service = "PayLink API", status = "Running" }));
app.MapOpenApi();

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

app.MapReconciliationEndpoints();
app.MapAuditLogsEndpoints();
app.MapAuthEndpoints();
app.MapWalletsEndpoints();
app.MapBillersEndpoints();
app.MapPaymentsEndpoints();
app.MapSupportEndpoints();
app.MapFeesEndpoints();
app.MapFraudEndpoints();
app.MapBillerCallbacksEndpoints();

app.Run();

public partial class Program { }
