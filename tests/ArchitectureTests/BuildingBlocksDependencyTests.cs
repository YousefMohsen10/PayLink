using NetArchTest.Rules;
using System.Reflection;
using PayLink.BuildingBlocks.Application.Contracts.Wallet;
using PayLink.BuildingBlocks.Infrastructure.Time;
using Xunit;

namespace PayLink.ArchitectureTests;

public sealed class BuildingBlocksDependencyTests
{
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
    [InlineData("PayLink.Modules.BillerIntegration.Application", "PayLink.Modules.AccountsWallet")]
    [InlineData("PayLink.Modules.BillerIntegration.Application", "PayLink.Modules.BillerCatalog")]
    [InlineData("PayLink.Modules.BillerIntegration.Application", "PayLink.Modules.PaymentProcessing")]
    [InlineData("PayLink.Modules.BillerCatalog.Application", "PayLink.Modules.AccountsWallet")]
    [InlineData("PayLink.Modules.AccountsWallet.Application", "PayLink.Modules.BillerIntegration")]
    public void Module_application_layers_do_not_reference_another_modules_implementation(string assemblyName, string forbiddenNamespace)
    {
        var result = Types.InAssembly(Assembly.Load(assemblyName))
            .ShouldNot().HaveDependencyOn(forbiddenNamespace).GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Biller_integration_is_the_only_module_owning_provider_specific_adapters()
    {
        var forbiddenDependency = "PayLink.Modules.BillerIntegration.Infrastructure.Adapters";
        foreach (var assemblyName in new[]
                 {
                     "PayLink.Modules.AccountsWallet.Application",
                     "PayLink.Modules.BillerCatalog.Application",
                     "PayLink.Modules.PaymentProcessing.Application"
                 })
        {
            var result = Types.InAssembly(Assembly.Load(assemblyName))
                .ShouldNot().HaveDependencyOn(forbiddenDependency).GetResult();
            Assert.True(result.IsSuccessful, $"{assemblyName}:{Environment.NewLine}{string.Join(Environment.NewLine, result.FailingTypeNames ?? [])}");
        }
    }
}
