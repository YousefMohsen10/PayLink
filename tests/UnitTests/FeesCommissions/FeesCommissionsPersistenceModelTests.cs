using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayLink.BuildingBlocks.Application.Contracts.Fees;
using PayLink.Modules.FeesCommissions.Application.Services;
using PayLink.Modules.FeesCommissions.Domain.Entities;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests.FeesCommissions;

public sealed class FeesCommissionsPersistenceModelTests
{
    [Fact]
    public void Ef_model_maps_tables_exact_decimal_columns_and_unique_indexes()
    {
        var options = new DbContextOptionsBuilder<FeesCommissionsDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new FeesCommissionsDbContext(options);

        var feeRule = context.Model.FindEntityType(typeof(FeeRule))!;
        var feeTier = context.Model.FindEntityType(typeof(FeeTier))!;
        var promotion = context.Model.FindEntityType(typeof(Promotion))!;
        var commission = context.Model.FindEntityType(typeof(Commission))!;

        Assert.Equal("FeeRules", feeRule.GetTableName());
        Assert.Equal("FeeTiers", feeTier.GetTableName());
        Assert.Equal("Promotions", promotion.GetTableName());
        Assert.Equal("Commissions", commission.GetTableName());

        Assert.Equal("decimal(18,2)", feeRule.FindProperty(nameof(FeeRule.FixedAmount))!.GetColumnType());
        Assert.Equal("decimal(5,4)", feeRule.FindProperty(nameof(FeeRule.PercentageRate))!.GetColumnType());
        Assert.Equal("decimal(18,2)", feeTier.FindProperty(nameof(FeeTier.FeeAmount))!.GetColumnType());
        Assert.Equal("decimal(18,2)", promotion.FindProperty(nameof(Promotion.FeeOverrideAmount))!.GetColumnType());
        Assert.Equal("decimal(18,2)", commission.FindProperty(nameof(Commission.Amount))!.GetColumnType());

        Assert.Contains(promotion.GetIndexes(), idx => idx.IsUnique && idx.Properties.Single().Name == nameof(Promotion.PromotionCode));
        Assert.Contains(commission.GetIndexes(), idx => idx.IsUnique && idx.Properties.Single().Name == nameof(Commission.PaymentId));
    }

    [Fact]
    public void Module_registration_wires_fee_calculator_and_admin_services()
    {
        var services = new ServiceCollection();
        services.AddFeesCommissionsModule("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True");

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<FeeCalculatorService>(scope.ServiceProvider.GetRequiredService<IFeeCalculator>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FeeAdminConfigurationService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CommissionSettlementService>());
    }

    [Fact]
    public void Ef_migrations_exist_and_match_current_model()
    {
        var options = new DbContextOptionsBuilder<FeesCommissionsDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True")
            .Options;

        using var context = new FeesCommissionsDbContext(options);

        Assert.NotEmpty(context.Database.GetMigrations());
        Assert.False(context.Database.HasPendingModelChanges());
    }
}
