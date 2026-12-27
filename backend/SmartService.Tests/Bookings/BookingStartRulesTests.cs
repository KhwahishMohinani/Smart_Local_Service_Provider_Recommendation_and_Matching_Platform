using SmartService.Application.Bookings;

namespace SmartService.Tests.Bookings;

public sealed class BookingStartRulesTests
{
    private static readonly DateTime SlotStart = new(2027, 1, 10, 12, 0, 0);
    private static readonly DateTime SlotEnd = SlotStart.AddHours(1);

    [Fact]
    public void Window_OpensFifteenMinutesBeforeTheSlot_AndClosesThirtyMinutesAfterItEnds()
    {
        Assert.Equal(SlotStart.AddMinutes(-15), BookingStartRules.WindowOpensAt(SlotStart));
        Assert.Equal(SlotEnd.AddMinutes(30), BookingStartRules.WindowClosesAt(SlotEnd));
    }

    [Theory]
    [InlineData(11, 44, false)]
    [InlineData(11, 45, true)]
    [InlineData(12, 0, true)]
    [InlineData(13, 30, true)]
    [InlineData(13, 31, false)]
    public void IsWindowOpen_MatchesTheArrivalWindow(int hour, int minute, bool expected)
    {
        var localNow = new DateTime(2027, 1, 10, hour, minute, 0);
        Assert.Equal(expected, BookingStartRules.IsWindowOpen(localNow, SlotStart, SlotEnd));
    }

    [Fact]
    public void GenerateOtp_IsAlwaysFourDigits()
    {
        for (var i = 0; i < 20; i++)
        {
            var otp = BookingStartRules.GenerateOtp();
            Assert.True(BookingStartRules.IsWellFormedOtp(otp));
        }
    }

    [Theory]
    [InlineData("1234", true)]
    [InlineData("0000", true)]
    [InlineData("123", false)]
    [InlineData("12345", false)]
    [InlineData("12a4", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsWellFormedOtp_AcceptsOnlyFourDigits(string? otp, bool expected)
    {
        Assert.Equal(expected, BookingStartRules.IsWellFormedOtp(otp));
    }
}
