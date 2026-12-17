using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;

public sealed class PaymentProcessingDbContextFactory : IDesignTimeDbContextFactory<PaymentProcessingDbContext>
{
    public PaymentProcessingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PayLink")
            ?? "Server=localhost,1433;Database=PayLink;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True";

        return new PaymentProcessingDbContext(
            new DbContextOptionsBuilder<PaymentProcessingDbContext>()
                .UseSqlServer(connectionString)
                .Options);
    }
}
