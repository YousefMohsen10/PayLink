using Microsoft.EntityFrameworkCore;
using PayLink.Modules.BillerIntegration.Domain.Entities;
using PayLink.Modules.BillerIntegration.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class BillerIntegrationPersistenceModelTests
{
    [Fact]
    public void Biller_integration_model_enforces_money_precision_timestamps_and_unique_indexes()
    {
        using var context = CreateContext();

        var transaction = context.Model.FindEntityType(typeof(BillerTransaction))!;
        var callbackLog = context.Model.FindEntityType(typeof(BillerCallbackLog))!;
        var retrySchedule = context.Model.FindEntityType(typeof(BillerRetrySchedule))!;

        Assert.Equal("decimal(18,2)", transaction.FindProperty(nameof(BillerTransaction.BillAmount))!.GetColumnType());
        Assert.Equal("datetime2", transaction.FindProperty(nameof(BillerTransaction.CreatedAtUtc))!.GetColumnType());
        Assert.Equal("datetime2", callbackLog.FindProperty(nameof(BillerCallbackLog.ReceivedAtUtc))!.GetColumnType());
        Assert.Equal("datetime2", retrySchedule.FindProperty(nameof(BillerRetrySchedule.ScheduledAtUtc))!.GetColumnType());

        Assert.Contains(
            transaction.GetIndexes(),
            index => index.IsUnique && index.Properties.Single().Name == nameof(BillerTransaction.PaymentReference));

        Assert.Contains(
            callbackLog.GetIndexes(),
            index => index.IsUnique
                && index.GetFilter() == "[IsDuplicate] = 0"
                && index.Properties.Select(p => p.Name).SequenceEqual(
                    [nameof(BillerCallbackLog.BillerCode), nameof(BillerCallbackLog.PaymentReference), nameof(BillerCallbackLog.ExternalCallbackId)]));

        Assert.Contains(
            retrySchedule.GetIndexes(),
            index => index.IsUnique
                && index.Properties.Select(p => p.Name).SequenceEqual(
                    [nameof(BillerRetrySchedule.BillerTransactionId), nameof(BillerRetrySchedule.AttemptNumber)]));
    }

    private static BillerIntegrationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BillerIntegrationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        return new BillerIntegrationDbContext(options);
    }
}
