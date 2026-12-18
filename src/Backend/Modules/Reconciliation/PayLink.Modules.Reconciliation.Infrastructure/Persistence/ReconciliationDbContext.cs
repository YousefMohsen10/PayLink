using Microsoft.EntityFrameworkCore;
using PayLink.Modules.Reconciliation.Domain.Entities;

namespace PayLink.Modules.Reconciliation.Infrastructure.Persistence;

public sealed class ReconciliationDbContext(DbContextOptions<ReconciliationDbContext> options) : DbContext(options)
{
    public DbSet<StoredReconciliationReport> Reports => Set<StoredReconciliationReport>();
    public DbSet<StoredPaymentOutcome> PaymentOutcomes => Set<StoredPaymentOutcome>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var report = modelBuilder.Entity<StoredReconciliationReport>();
        report.ToTable("ReconciliationReports");
        report.HasKey(x => x.ReportId);
        report.Property(x => x.BillerCode).HasMaxLength(64).IsRequired();
        report.Property(x => x.BusinessDate).HasColumnType("date");
        report.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        report.HasIndex(x => new { x.BillerCode, x.BusinessDate });

        var outcome = modelBuilder.Entity<StoredPaymentOutcome>();
        outcome.ToTable("ReconciliationPaymentOutcomes");
        outcome.HasKey(x => x.EventId);
        outcome.Property(x => x.PaymentReference).HasMaxLength(128).IsRequired();
        outcome.Property(x => x.BillerName).HasMaxLength(128).IsRequired();
        outcome.Property(x => x.BillAmount).HasPrecision(18, 2);
        outcome.Property(x => x.ServiceFee).HasPrecision(18, 2);
        outcome.Property(x => x.TotalAmount).HasPrecision(18, 2);
        outcome.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(32);
        outcome.Property(x => x.OccurredAtUtc).HasColumnType("datetimeoffset");
        outcome.HasIndex(x => new { x.PaymentId, x.OccurredAtUtc });
    }
}

public sealed class StoredPaymentOutcome
{
    public Guid EventId { get; set; }
    public Guid PaymentId { get; set; }
    public Guid AccountId { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    public string BillerName { get; set; } = string.Empty;
    public decimal BillAmount { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentOutcomeStatus Outcome { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
}

public sealed class StoredReconciliationReport
{
    public Guid ReportId { get; set; }
    public string BillerCode { get; set; } = string.Empty;
    public DateOnly BusinessDate { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
}
