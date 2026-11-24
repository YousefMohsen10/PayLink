using PayLink.Api;

var builder = WebApplication.CreateBuilder(args);

// ConnectionStrings:PayLink is supplied through environment configuration in
// Compose. No database connection is opened until data access is implemented.

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new { service = "PayLink API", status = "Running" }));
app.MapGet("/api/health", () => Results.Ok(HealthResponse.Create()));

app.Run();

public partial class Program { }
