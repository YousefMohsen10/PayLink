using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayLink.BuildingBlocks.Application.Contracts.Fraud;
using PayLink.Modules.FraudChecks.Application.Services;
using PayLink.Modules.FraudChecks.Domain.Entities;
using PayLink.Modules.FraudChecks.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests.FraudChecks;

public sealed class FraudChecksPersistenceModelTests
{
    [Fact]
    public void Ef_model_maps_fraud_tables_and_exact_decimal_columns()
    {
        var options = new DbContextOptionsBuilder<FraudChecksDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new FraudChecksDbContext(options);

        var config = context.Model.FindEntityType(typeof(FraudConfiguration))!;
        var blockState = context.Model.FindEntityType(typeof(AccountBlockState))!;
        var attempt = context.Model.FindEntityType(typeof(FraudPaymentAttempt))!;

        Assert.Equal("FraudConfigurations", config.GetTableName());
        Assert.Equal("AccountBlockStates", blockState.GetTableName());
        Assert.Equal("FraudPaymentAttempts", attempt.GetTableName());

        Assert.Equal("decimal(18,2)", config.FindProperty(nameof(FraudConfiguration.BasicDailyLimit))!.GetColumnType());
        Assert.Equal("decimal(18,2)", config.FindProperty(nameof(FraudConfiguration.VerifiedDailyLimit))!.GetColumnType());
        Assert.Equal("decimal(18,2)", config.FindProperty(nameof(FraudConfiguration.MinSinglePayment))!.GetColumnType());
        Assert.Equal("decimal(18,2)", config.FindProperty(nameof(FraudConfiguration.MaxSinglePayment))!.GetColumnType());
        Assert.Equal("decimal(18,2)", attempt.FindProperty(nameof(FraudPaymentAttempt.BillAmount))!.GetColumnType());
    }

    [Fact]
    public void Module_registration_wires_fraud_assessment_and_admin_service()
    {
        var services = new ServiceCollection();
        services.AddFraudChecksModule("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True");

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<FraudAssessmentService>(scope.ServiceProvider.GetRequiredService<IFraudAssessment>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FraudAdminService>());
    }

    [Fact]
    public void Ef_migrations_exist_and_match_current_model()
    {
        var options = new DbContextOptionsBuilder<FraudChecksDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new FraudChecksDbContext(options);

        Assert.NotEmpty(context.Database.GetMigrations());
        Assert.False(context.Database.HasPendingModelChanges());
    }
}
