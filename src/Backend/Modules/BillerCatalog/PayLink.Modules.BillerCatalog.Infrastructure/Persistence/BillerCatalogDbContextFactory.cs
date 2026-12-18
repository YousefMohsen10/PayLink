using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence;

public sealed class BillerCatalogDbContextFactory : IDesignTimeDbContextFactory<BillerCatalogDbContext>
{
    public BillerCatalogDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PayLink")
            ?? "Server=localhost,1433;Database=PayLink;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True";

        return new BillerCatalogDbContext(new DbContextOptionsBuilder<BillerCatalogDbContext>().UseSqlServer(connectionString).Options);
    }
}
