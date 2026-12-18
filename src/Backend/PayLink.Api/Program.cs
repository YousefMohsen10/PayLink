using PayLink.Api;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PayLink.Api.Endpoints;
using PayLink.Api.Integrations;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using PayLink.Modules.AccountsWallet.Infrastructure.Security;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence;
using PayLink.Modules.BillerIntegration.Infrastructure.Persistence;
using PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;
using PayLink.Modules.Reconciliation.Application.Contracts;
using PayLink.Modules.Reconciliation.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PayLink")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=PayLink;Trusted_Connection=True;TrustServerCertificate=True";

builder.Services.AddAccountsWalletModule(builder.Configuration, connectionString);
builder.Services.AddBillerCatalogPersistence(connectionString);
builder.Services.AddBillerIntegrationModule(builder.Configuration, connectionString);
builder.Services.AddPaymentProcessingModule(connectionString);
builder.Services.AddReconciliationPersistence(connectionString);
builder.Services.AddScoped<IReconciliationPaymentGateway, PaymentProcessingReconciliationGateway>();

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

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new { service = "PayLink API", status = "Running" }));
app.MapGet("/api/health", () => Results.Ok(HealthResponse.Create()));
app.MapReconciliationEndpoints();
app.MapAuthEndpoints();
app.MapWalletsEndpoints();
app.MapBillersEndpoints();
app.MapBillerCallbacksEndpoints();

app.Run();

public partial class Program { }
