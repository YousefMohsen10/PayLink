using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayLink.Modules.FraudChecks.Domain.Entities;

namespace PayLink.Modules.FraudChecks.Infrastructure.Persistence.Configurations;

public sealed class FraudPaymentAttemptConfiguration : IEntityTypeConfiguration<FraudPaymentAttempt>
{
    public void Configure(EntityTypeBuilder<FraudPaymentAttempt> builder)
    {
        builder.ToTable("FraudPaymentAttempts");
        builder.HasKey(attempt => attempt.AttemptId);
        builder.Property(attempt => attempt.AccountId).IsRequired();
        builder.Property(attempt => attempt.BillAmount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(attempt => attempt.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(attempt => attempt.AttemptedAtUtc).HasColumnType("datetime2").IsRequired();
        builder.HasIndex(attempt => new { attempt.AccountId, attempt.AttemptedAtUtc });
        builder.HasIndex(attempt => attempt.PaymentId);
    }
}
