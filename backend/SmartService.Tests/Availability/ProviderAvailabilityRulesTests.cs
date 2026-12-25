using SmartService.Application.Availability;
using SmartService.Domain.Entities;

namespace SmartService.Tests.Availability;

public sealed class ProviderAvailabilityRulesTests
{
    // 2027-01-11 is a Monday.
    private static readonly DateTime MondayTen = new(2027, 1, 11, 10, 0, 0);

    [Fact]
    public void IsWithinWorkingHours_AcceptsSlotInsideARange()
    {
        var hours = new[] { Range(DayOfWeek.Monday, 9, 13) };

        Assert.True(ProviderAvailabilityRules.IsWithinWorkingHours(hours, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void IsWithinWorkingHours_AcceptsSlotEndingExactlyWhenTheRangeEnds()
    {
        var hours = new[] { Range(DayOfWeek.Monday, 9, 11) };

        Assert.True(ProviderAvailabilityRules.IsWithinWorkingHours(hours, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void IsWithinWorkingHours_RejectsSlotRunningPastTheRange()
    {
        var hours = new[] { Range(DayOfWeek.Monday, 9, 10) };

        Assert.False(ProviderAvailabilityRules.IsWithinWorkingHours(hours, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void IsWithinWorkingHours_RejectsSlotInTheGapBetweenTwoRanges()
    {
        var hours = new[] { Range(DayOfWeek.Monday, 9, 10), Range(DayOfWeek.Monday, 15, 19) };

        Assert.False(ProviderAvailabilityRules.IsWithinWorkingHours(hours, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void IsWithinWorkingHours_RejectsSlotOnADayWithoutHours()
    {
        var hours = new[] { Range(DayOfWeek.Tuesday, 0, 23) };

        Assert.False(ProviderAvailabilityRules.IsWithinWorkingHours(hours, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void IsWithinWorkingHours_TreatsMidnightEndAsEndOfDay()
    {
        var lateSlot = MondayTen.Date.AddHours(23);
        var hours = new[]
        {
            new ProviderWorkingHours { DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(18, 0), EndTime = TimeOnly.MinValue }
        };

        Assert.True(ProviderAvailabilityRules.IsWithinWorkingHours(hours, lateSlot, lateSlot.AddHours(1)));
    }

    [Fact]
    public void OverlapsTimeOff_IsTrue_WhenTimeOffCoversPartOfTheSlot()
    {
        var timeOff = new[] { Block(MondayTen.AddMinutes(30), MondayTen.AddHours(3)) };

        Assert.True(ProviderAvailabilityRules.OverlapsTimeOff(timeOff, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void OverlapsTimeOff_IsFalse_WhenTimeOffEndsExactlyAsTheSlotStarts()
    {
        var timeOff = new[] { Block(MondayTen.AddHours(-2), MondayTen) };

        Assert.False(ProviderAvailabilityRules.OverlapsTimeOff(timeOff, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void OverlapsTimeOff_IsFalse_WhenTimeOffStartsExactlyAsTheSlotEnds()
    {
        var timeOff = new[] { Block(MondayTen.AddHours(1), MondayTen.AddHours(4)) };

        Assert.False(ProviderAvailabilityRules.OverlapsTimeOff(timeOff, MondayTen, MondayTen.AddHours(1)));
    }

    [Fact]
    public void HasOverlappingRanges_DetectsOverlapOnTheSameDayOnly()
    {
        Assert.True(ProviderAvailabilityRules.HasOverlappingRanges(
            [Range(DayOfWeek.Monday, 9, 13), Range(DayOfWeek.Monday, 12, 18)]));
        Assert.False(ProviderAvailabilityRules.HasOverlappingRanges(
            [Range(DayOfWeek.Monday, 9, 13), Range(DayOfWeek.Monday, 13, 18)]));
        Assert.False(ProviderAvailabilityRules.HasOverlappingRanges(
            [Range(DayOfWeek.Monday, 9, 13), Range(DayOfWeek.Tuesday, 9, 13)]));
    }

    [Fact]
    public void IsValidRange_RequiresEndAfterStart_WithMidnightMeaningEndOfDay()
    {
        Assert.True(ProviderAvailabilityRules.IsValidRange(new TimeOnly(9, 0), new TimeOnly(17, 0)));
        Assert.True(ProviderAvailabilityRules.IsValidRange(new TimeOnly(9, 0), TimeOnly.MinValue));
        Assert.False(ProviderAvailabilityRules.IsValidRange(new TimeOnly(17, 0), new TimeOnly(9, 0)));
        Assert.False(ProviderAvailabilityRules.IsValidRange(new TimeOnly(9, 0), new TimeOnly(9, 0)));
    }

    private static ProviderWorkingHours Range(DayOfWeek day, int startHour, int endHour) => new()
    {
        DayOfWeek = day,
        StartTime = new TimeOnly(startHour, 0),
        EndTime = new TimeOnly(endHour, 0)
    };

    private static ProviderTimeOff Block(DateTime startsAt, DateTime endsAt) => new()
    {
        StartsAt = startsAt,
        EndsAt = endsAt
    };
}
