using SmartService.Application.Matching;

namespace SmartService.Tests.Matching;

public sealed class MatchingTimeRulesTests
{
    private static readonly DateTime SlotStartUtc = new(2027, 1, 10, 4, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void MatchingDeadlineUtc_IsTwoHoursBeforeTheSlot()
    {
        Assert.Equal(SlotStartUtc.AddHours(-2), MatchingTimeRules.MatchingDeadlineUtc(SlotStartUtc));
    }

    [Fact]
    public void OfferExpiryUtc_GivesAFullFifteenMinutes_WhenTheCutoffIsFarAway()
    {
        var deadline = MatchingTimeRules.MatchingDeadlineUtc(SlotStartUtc);
        var now = deadline.AddHours(-1);

        Assert.Equal(now.AddMinutes(15), MatchingTimeRules.OfferExpiryUtc(now, deadline));
    }

    [Fact]
    public void OfferExpiryUtc_StopsAtTheCutoff_WhenFifteenMinutesWouldRunPastIt()
    {
        // For a 10:00 slot the cutoff is 08:00, so an offer sent at 07:50 expires at 08:00, not 08:05.
        var deadline = MatchingTimeRules.MatchingDeadlineUtc(SlotStartUtc);
        var now = deadline.AddMinutes(-10);

        Assert.Equal(deadline, MatchingTimeRules.OfferExpiryUtc(now, deadline));
    }

    [Fact]
    public void CanStillOffer_IsFalse_FromTheCutoffOnwards()
    {
        var deadline = MatchingTimeRules.MatchingDeadlineUtc(SlotStartUtc);

        Assert.True(MatchingTimeRules.CanStillOffer(deadline.AddTicks(-1), deadline));
        Assert.False(MatchingTimeRules.CanStillOffer(deadline, deadline));
        Assert.False(MatchingTimeRules.CanStillOffer(deadline.AddMinutes(1), deadline));
    }

    [Fact]
    public void HasMinimumLeadTime_RequiresTwoHoursFifteenMinutes()
    {
        Assert.True(MatchingTimeRules.HasMinimumLeadTime(SlotStartUtc.AddMinutes(-135), SlotStartUtc));
        Assert.False(MatchingTimeRules.HasMinimumLeadTime(SlotStartUtc.AddMinutes(-134), SlotStartUtc));
    }

    [Theory]
    [InlineData(135, "2 hours 15 minutes")]
    [InlineData(120, "2 hours")]
    [InlineData(61, "1 hour 1 minute")]
    [InlineData(15, "15 minutes")]
    public void Describe_FormatsHoursAndMinutes(int minutes, string expected)
    {
        Assert.Equal(expected, MatchingTimeRules.Describe(TimeSpan.FromMinutes(minutes)));
    }

    [Theory]
    [InlineData(10, 0, true)]
    [InlineData(0, 0, true)]
    [InlineData(10, 30, false)]
    [InlineData(10, 1, false)]
    public void IsWholeHour_AcceptsOnlyTimesOnTheHour(int hour, int minute, bool expected)
    {
        Assert.Equal(expected, MatchingTimeRules.IsWholeHour(new TimeOnly(hour, minute)));
    }
}
