using NetArchTest.Rules;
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
}
