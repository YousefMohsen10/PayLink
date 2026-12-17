using Microsoft.EntityFrameworkCore;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence;

public sealed class BillerIntegrationDbContext(DbContextOptions<BillerIntegrationDbContext> options) : DbContext(options)
{
    public DbSet<BillerTransaction> BillerTransactions => Set<BillerTransaction>();
    public DbSet<BillerCallbackLog> BillerCallbackLogs => Set<BillerCallbackLog>();
    public DbSet<BillerRetrySchedule> BillerRetrySchedules => Set<BillerRetrySchedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillerIntegrationDbContext).Assembly);
    }
}
