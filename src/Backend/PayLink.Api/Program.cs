using PayLink.Api;
using PayLink.Api.Endpoints;
using PayLink.Api.Integrations;
using PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Reconciliation and payment persistence share the PayLink database. The host
// remains bootable without a connection string for health-only development use.
var connectionString = builder.Configuration.GetConnectionString("PayLink");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddPaymentProcessingModule(connectionString);
    builder.Services.AddReconciliationPersistence(connectionString);
    builder.Services.AddScoped<IReconciliationPaymentGateway, PaymentProcessingReconciliationGateway>();
}

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "PayLink API", status = "Running" }));
app.MapGet("/api/health", () => Results.Ok(HealthResponse.Create()));
app.MapReconciliationEndpoints();

app.Run();

public partial class Program { }
