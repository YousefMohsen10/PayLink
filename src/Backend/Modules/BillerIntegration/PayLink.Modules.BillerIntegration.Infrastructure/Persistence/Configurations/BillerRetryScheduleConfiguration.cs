using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.BillerIntegration.Domain.Entities;

namespace PayLink.Modules.BillerIntegration.Infrastructure.Persistence.Configurations;

public sealed class BillerRetryScheduleConfiguration : IEntityTypeConfiguration<BillerRetrySchedule>
{
    public void Configure(EntityTypeBuilder<BillerRetrySchedule> builder)
    {
        builder.ToTable("BillerRetrySchedules");
        builder.HasKey(schedule => schedule.BillerRetryScheduleId);
        builder.Property(schedule => schedule.PaymentReference).HasMaxLength(100).IsRequired();
        builder.Property(schedule => schedule.CommandType).HasMaxLength(64).IsRequired();
        builder.Property(schedule => schedule.ScheduledAtUtc).HasColumnType("datetime2").IsRequired();
        builder.Property(schedule => schedule.ExecutedAtUtc).HasColumnType("datetime2");
        builder.Property(schedule => schedule.Outcome).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(schedule => schedule.ErrorMessage).HasMaxLength(500);
        builder.HasIndex(schedule => new { schedule.BillerTransactionId, schedule.AttemptNumber }).IsUnique();
        builder.HasIndex(schedule => new { schedule.Outcome, schedule.ScheduledAtUtc });
        builder.HasOne(schedule => schedule.BillerTransaction)
            .WithMany(nameof(BillerTransaction.RetrySchedules))
            .HasForeignKey(schedule => schedule.BillerTransactionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
