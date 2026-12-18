using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence;

public sealed class BillerIntegrationDbContextFactory : IDesignTimeDbContextFactory<BillerIntegrationDbContext>
{
    public BillerIntegrationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PayLink")
            ?? "Server=localhost,1433;Database=PayLink;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True";

        return new BillerIntegrationDbContext(
            new DbContextOptionsBuilder<BillerIntegrationDbContext>()
                .UseSqlServer(connectionString)
                .Options);
    }
}
