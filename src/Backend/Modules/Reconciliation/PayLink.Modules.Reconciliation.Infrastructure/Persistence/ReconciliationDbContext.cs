using Microsoft.EntityFrameworkCore;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence;

public sealed class ReconciliationDbContext(DbContextOptions<ReconciliationDbContext> options) : DbContext(options)
{
    public DbSet<StoredReconciliationReport> Reports => Set<StoredReconciliationReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var report = modelBuilder.Entity<StoredReconciliationReport>();
        report.ToTable("ReconciliationReports");
        report.HasKey(x => x.ReportId);
        report.Property(x => x.BillerCode).HasMaxLength(64).IsRequired();
        report.Property(x => x.BusinessDate).HasColumnType("date");
        report.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        report.HasIndex(x => new { x.BillerCode, x.BusinessDate });
    }
}

public sealed class StoredReconciliationReport
{
    public Guid ReportId { get; set; }
    public string BillerCode { get; set; } = string.Empty;
    public DateOnly BusinessDate { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
}
