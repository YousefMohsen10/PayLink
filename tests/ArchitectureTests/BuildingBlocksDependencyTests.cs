using System.Reflection;
using NetArchTest.Rules;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.BuildingBlocks.Infrastructure.Time;
using Xunit;

namespace PayLink.ArchitectureTests;

public sealed class BuildingBlocksDependencyTests
{
    private static readonly string[] AllModuleNames =
    [
        "AccountsWallet",
        "BillerCatalog",
        "BillerIntegration",
        "FeesCommissions",
        "FraudChecks",
        "Notifications",
        "PaymentProcessing",
        "Reconciliation"
    ];

    [Fact]
    public void Application_contracts_do_not_depend_on_business_modules()
    {
        var result = Types
            .InAssembly(typeof(IWalletOperations).Assembly)
            .ShouldNot()
            .HaveDependencyOn("PayLink.Modules")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Infrastructure_primitives_do_not_depend_on_business_modules()
    {
        var result = Types
            .InAssembly(typeof(SystemDateTimeProvider).Assembly)
            .ShouldNot()
            .HaveDependencyOn("PayLink.Modules")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }

    [Theory]
    [MemberData(nameof(AllCrossModuleIsolationPairs))]
    public void Module_layers_do_not_reference_any_other_modules_internals(string assemblyName, string forbiddenNamespace)
    {
        var result = Types.InAssembly(Assembly.Load(assemblyName))
            .ShouldNot().HaveDependencyOn(forbiddenNamespace).GetResult();

        Assert.True(result.IsSuccessful, $"{assemblyName} -> {forbiddenNamespace}:{Environment.NewLine}{string.Join(Environment.NewLine, result.FailingTypeNames ?? [])}");
    }

    [Theory]
    [MemberData(nameof(AllDomainAssemblyNames))]
    public void Domain_layers_have_zero_dependency_on_persistence_web_or_outer_layers(string domainAssemblyName)
    {
        var assembly = Assembly.Load(domainAssemblyName);
        foreach (var forbidden in new[]
                 {
                     "Microsoft.EntityFrameworkCore",
                     "Microsoft.AspNetCore",
                     "PayLink.Api",
                     "PayLink.BuildingBlocks.Infrastructure"
                 })
        {
            var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOn(forbidden).GetResult();
            Assert.True(result.IsSuccessful, $"{domainAssemblyName} -> {forbidden}:{Environment.NewLine}{string.Join(Environment.NewLine, result.FailingTypeNames ?? [])}");
        }
    }

    [Fact]
    public void Biller_integration_is_the_only_module_owning_provider_specific_adapters()
    {
        const string forbiddenDependency = "PayLink.Modules.BillerIntegration.Infrastructure.Adapters";
        foreach (var module in AllModuleNames.Where(m => m != "BillerIntegration"))
        {
            foreach (var layer in new[] { "Domain", "Application", "Infrastructure" })
            {
                var assemblyName = $"PayLink.Modules.{module}.{layer}";
                var result = Types.InAssembly(Assembly.Load(assemblyName))
                    .ShouldNot().HaveDependencyOn(forbiddenDependency).GetResult();
                Assert.True(result.IsSuccessful, $"{assemblyName}:{Environment.NewLine}{string.Join(Environment.NewLine, result.FailingTypeNames ?? [])}");
            }
        }
    }

    public static IEnumerable<object[]> AllCrossModuleIsolationPairs()
    {
        foreach (var sourceModule in AllModuleNames)
        {
            foreach (var layer in new[] { "Domain", "Application", "Infrastructure" })
            {
                var assemblyName = $"PayLink.Modules.{sourceModule}.{layer}";
                foreach (var otherModule in AllModuleNames.Where(m => m != sourceModule))
                {
                    yield return [assemblyName, $"PayLink.Modules.{otherModule}"];
                }
            }
        }
    }

    public static IEnumerable<object[]> AllDomainAssemblyNames() =>
        AllModuleNames.Select(m => new object[] { $"PayLink.Modules.{m}.Domain" });
}
