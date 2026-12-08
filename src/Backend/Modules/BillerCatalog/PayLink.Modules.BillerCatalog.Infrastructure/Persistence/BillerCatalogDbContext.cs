using Microsoft.EntityFrameworkCore;
using PayLink.Modules.BillerCatalog.Domain.Entities;

namespace PayLink.Modules.BillerCatalog.Infrastructure.Persistence;

public sealed class BillerCatalogDbContext(DbContextOptions<BillerCatalogDbContext> options) : DbContext(options)
{
    public DbSet<Biller> Billers => Set<Biller>();
    public DbSet<BillerService> BillerServices => Set<BillerService>();
    public DbSet<BillerRequiredField> BillerRequiredFields => Set<BillerRequiredField>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BillerCatalogDbContext).Assembly);
    }
}
