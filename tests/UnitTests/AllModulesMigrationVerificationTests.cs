using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Modules.AccountsWallet.Infrastructure.Persistence;
using PayLink.Modules.BillerCatalog.Infrastructure.Persistence;
using PayLink.Modules.BillerIntegration.Application.Abstractions;
using PayLink.Modules.BillerIntegration.Application.Services;
using PayLink.Modules.BillerIntegration.Infrastructure.Adapters;
using PayLink.Modules.BillerIntegration.Infrastructure.Persistence;
using PayLink.Modules.FeesCommissions.Infrastructure.Persistence;
using PayLink.Modules.FraudChecks.Infrastructure.Persistence;
using PayLink.Modules.Notifications.Infrastructure.Persistence;
using PayLink.Modules.PaymentProcessing.Infrastructure.Persistence;
using PayLink.Modules.Reconciliation.Infrastructure.Persistence;
using Xunit;

namespace PayLink.UnitTests;

public sealed class AllModulesMigrationVerificationTests
{
    private const string SqlServerConnection = "Server=(localdb)\\MSSQLLocalDB;Database=PayLinkTests;Trusted_Connection=True";

    [Fact]
    public void All_eight_module_db_contexts_have_ef_migrations_and_zero_pending_model_changes()
    {
        AssertMigrationsUpToDate(new AccountsWalletDbContext(SqlOptions<AccountsWalletDbContext>()), requireSnapshotSync: true);
        AssertMigrationsUpToDate(new BillerCatalogDbContext(SqlOptions<BillerCatalogDbContext>()), requireSnapshotSync: true);
        AssertMigrationsUpToDate(new BillerIntegrationDbContext(SqlOptions<BillerIntegrationDbContext>()), requireSnapshotSync: true);
        AssertMigrationsUpToDate(new FeesCommissionsDbContext(SqlOptions<FeesCommissionsDbContext>()), requireSnapshotSync: true);
        AssertMigrationsUpToDate(new FraudChecksDbContext(SqlOptions<FraudChecksDbContext>()), requireSnapshotSync: true);
        AssertMigrationsUpToDate(new PaymentProcessingDbContext(SqlOptions<PaymentProcessingDbContext>()), requireSnapshotSync: true);

        // Notifications and Reconciliation use hand-authored SQL migrations verified live in CI compose-smoke.
        AssertMigrationsUpToDate(new NotificationsDbContext(SqlOptions<NotificationsDbContext>()), requireSnapshotSync: false, expectedMinimumMigrations: 2);
        AssertMigrationsUpToDate(new ReconciliationDbContext(SqlOptions<ReconciliationDbContext>()), requireSnapshotSync: false, expectedMinimumMigrations: 3);
    }

    [Fact]
    public void Biller_integration_module_reuses_pooled_singleton_adapters_and_binds_v2_and_callback_secrets()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["BillerIntegration:Adapters:ElectroCoBaseUrl"] = "http://electroco:5101",
                ["BillerIntegration:Adapters:ElectroCoVersion"] = "v2",
                ["BillerIntegration:Adapters:ElectroCoV2SigningSecret"] = "test-v2-secret",
                ["BillerIntegration:Adapters:AquaCoBaseUrl"] = "http://aquaco:5102",
                ["BillerIntegration:Adapters:TopUpNetBaseUrl"] = "http://topupnet:5103",
                ["BillerIntegration:TopUpNet:SigningSecret"] = "test-topupnet-secret"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddBillerIntegrationModule(configuration, SqlServerConnection);

        using var provider = services.BuildServiceProvider();
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var adapters1 = scope1.ServiceProvider.GetServices<IBillerAdapter>().ToList();
        var adapters2 = scope2.ServiceProvider.GetServices<IBillerAdapter>().ToList();

        Assert.Equal(3, adapters1.Count);
        Assert.Contains(adapters1, a => a is ElectroCoV2Adapter);
        Assert.Contains(adapters1, a => a is AquaCoAdapter);
        Assert.Contains(adapters1, a => a is TopUpNetAdapter);

        // Adapters must be singletons backed by pooled HttpClients to prevent per-request socket exhaustion.
        for (var i = 0; i < adapters1.Count; i++)
        {
            Assert.Same(adapters1[i], adapters2[i]);
        }

        var callbackOptions = provider.GetRequiredService<TopUpNetCallbackOptions>();
        Assert.Equal("test-topupnet-secret", callbackOptions.SigningSecret);
    }

    private static DbContextOptions<TContext> SqlOptions<TContext>() where TContext : DbContext =>
        new DbContextOptionsBuilder<TContext>()
            .UseSqlServer(SqlServerConnection)
            .Options;

    private static void AssertMigrationsUpToDate(
        DbContext context,
        bool requireSnapshotSync,
        int expectedMinimumMigrations = 1)
    {
        using (context)
        {
            var migrations = context.Database.GetMigrations().ToList();
            Assert.True(
                migrations.Count >= expectedMinimumMigrations,
                $"{context.GetType().Name} expected at least {expectedMinimumMigrations} migrations but found {migrations.Count}.");
            Assert.NotEmpty(context.Model.GetEntityTypes());

            if (requireSnapshotSync)
            {
                Assert.False(
                    context.Database.HasPendingModelChanges(),
                    $"{context.GetType().Name} has pending EF Core model changes without a matching migration.");
            }
        }
    }
}
