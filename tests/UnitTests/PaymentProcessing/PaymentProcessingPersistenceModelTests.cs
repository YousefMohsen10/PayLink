using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Modules.PaymentProcessing.Application.Abstractions;
using PayLink.Modules.PaymentProcessing.Domain.Entities;
using PayLink.Modules.PaymentProcessing.Domain.Enums;
using PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests.PaymentProcessing;

public sealed class PaymentProcessingPersistenceModelTests
{
    [Fact]
    public void Ef_model_maps_payment_tables_exact_decimal_columns_and_idempotency_uniqueness()
    {
        var options = new DbContextOptionsBuilder<PaymentProcessingDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new PaymentProcessingDbContext(options);

        var payment = context.Model.FindEntityType(typeof(Payment))!;
        var history = context.Model.FindEntityType(typeof(PaymentStateHistory))!;
        var idempotency = context.Model.FindEntityType(typeof(IdempotencyRecord))!;
        var refund = context.Model.FindEntityType(typeof(RefundRequest))!;

        Assert.Equal("Payments", payment.GetTableName());
        Assert.Equal("PaymentStateHistories", history.GetTableName());
        Assert.Equal("IdempotencyRecords", idempotency.GetTableName());
        Assert.Equal("RefundRequests", refund.GetTableName());

        Assert.Equal("decimal(18,2)", payment.FindProperty(nameof(Payment.BillAmount))!.GetColumnType());
        Assert.Equal("decimal(18,2)", payment.FindProperty(nameof(Payment.ServiceFee))!.GetColumnType());
        Assert.Equal("decimal(18,2)", payment.FindProperty(nameof(Payment.TotalAmount))!.GetColumnType());
        Assert.Equal("decimal(18,2)", refund.FindProperty(nameof(RefundRequest.Amount))!.GetColumnType());
        Assert.Equal("char(64)", idempotency.FindProperty(nameof(IdempotencyRecord.RequestHash))!.GetColumnType());

        Assert.Contains(payment.GetIndexes(), idx => idx.IsUnique && idx.Properties.Single().Name == nameof(Payment.PaymentReference));
        Assert.Contains(idempotency.GetIndexes(), idx =>
            idx.IsUnique
            && idx.Properties.Count == 2
            && idx.Properties.Any(p => p.Name == nameof(IdempotencyRecord.AccountId))
            && idx.Properties.Any(p => p.Name == nameof(IdempotencyRecord.IdempotencyKey)));
    }

    [Fact]
    public void State_history_is_enforced_append_only_by_db_context()
    {
        var options = new DbContextOptionsBuilder<PaymentProcessingDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new PaymentProcessingDbContext(options);
        var entry = new PaymentStateHistory(Guid.NewGuid(), null, PaymentState.Initiated, "Init", null, "SYSTEM", DateTimeOffset.UtcNow);
        context.Attach(entry);
        context.Entry(entry).State = EntityState.Modified;

        Assert.Throws<InvalidOperationException>(() => context.SaveChanges());
    }

    [Fact]
    public void Module_registration_registers_payment_db_context_and_repository()
    {
        var services = new ServiceCollection();
        services.AddPaymentProcessingModule("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True");

        Assert.Contains(services, d => d.ServiceType == typeof(PaymentProcessingDbContext));
        Assert.Contains(services, d => d.ServiceType == typeof(IPaymentRepository));
    }

    [Fact]
    public void Ef_migrations_exist_and_match_current_model()
    {
        var options = new DbContextOptionsBuilder<PaymentProcessingDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new PaymentProcessingDbContext(options);

        Assert.NotEmpty(context.Database.GetMigrations());
        Assert.False(context.Database.HasPendingModelChanges());
    }
}
