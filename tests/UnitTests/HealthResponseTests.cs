using PayLink.Api;
using Xunit;

namespace PayLink.UnitTests;

public sealed class HealthResponseTests
{
    [Fact]
    public void Create_returns_healthy_status_for_paylink_api()
    {
        var response = HealthResponse.Create();

        Assert.Equal("Healthy", response.Status);
        Assert.Equal("PayLink API", response.Service);
    }
}
