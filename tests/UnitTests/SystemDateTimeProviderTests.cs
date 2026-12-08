using PayLink.BuildingBlocks.Infrastructure.Time;
using Xunit;

namespace PayLink.UnitTests;

public sealed class SystemDateTimeProviderTests
{
    [Fact]
    public void UtcNow_returns_a_utc_timestamp()
    {
        var provider = new SystemDateTimeProvider();

        var actual = provider.UtcNow;

        Assert.Equal(TimeSpan.Zero, actual.Offset);
        Assert.InRange(actual, DateTimeOffset.UtcNow.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1));
    }
}
