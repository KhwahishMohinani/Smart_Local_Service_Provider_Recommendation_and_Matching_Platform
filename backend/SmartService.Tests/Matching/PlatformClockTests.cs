using SmartService.Application.Common.Time;
using SmartService.Tests.Common;

namespace SmartService.Tests.Matching;

public sealed class PlatformClockTests
{
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById(PlatformClock.DefaultTimeZoneId);

    [Fact]
    public void ToUtc_UsesThePlatformTimeZone_NotTheServerTimeZone()
    {
        var clock = new PlatformClock(TimeProvider.System, India);

        var utc = clock.ToUtc(new DateTime(2027, 1, 10, 10, 0, 0));

        Assert.Equal(new DateTime(2027, 1, 10, 4, 30, 0, DateTimeKind.Utc), utc);
    }

    [Fact]
    public void LocalNow_FollowsTheInjectedTimeProvider()
    {
        var timeProvider = new ManualTimeProvider();
        timeProvider.Set(new DateTimeOffset(2027, 1, 10, 4, 30, 0, TimeSpan.Zero));
        var clock = new PlatformClock(timeProvider, India);

        Assert.Equal(new DateTime(2027, 1, 10, 10, 0, 0), clock.LocalNow);

        timeProvider.Advance(TimeSpan.FromMinutes(16));
        Assert.Equal(new DateTime(2027, 1, 10, 10, 16, 0), clock.LocalNow);
    }
}
