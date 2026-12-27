using SmartService.Application.Bookings;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Tests.Bookings;

public sealed class BookingRatingRulesTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(0, false)]
    [InlineData(6, false)]
    public void HasValidStars_AcceptsWholeStarsFromOneToFive(int stars, bool expected)
    {
        Assert.Equal(expected, BookingRatingRules.HasValidStars(stars));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    [InlineData("  On time.  ", "On time.")]
    public void NormalizeComment_TrimsBlankCommentsToNull(string? comment, string? expected)
    {
        Assert.Equal(expected, BookingRatingRules.NormalizeComment(comment));
    }

    [Fact]
    public void AverageStars_RoundsToTwoDecimalPlaces()
    {
        Assert.Equal(0m, BookingRatingRules.AverageStars([]));
        Assert.Equal(4.00m, BookingRatingRules.AverageStars([5, 3]));
        Assert.Equal(4.67m, BookingRatingRules.AverageStars([5, 5, 4]));
    }

    [Fact]
    public void CanCustomerRate_RequiresACompletedPaidUnratedBooking()
    {
        var booking = new Booking
        {
            Status = BookingStatus.Completed,
            PaymentStatus = BookingPaymentStatus.Paid
        };

        Assert.True(BookingRatingRules.CanCustomerRate(booking));

        booking.PaymentStatus = BookingPaymentStatus.Unpaid;
        Assert.False(BookingRatingRules.CanCustomerRate(booking));

        booking.PaymentStatus = BookingPaymentStatus.Paid;
        booking.Status = BookingStatus.InProgress;
        Assert.False(BookingRatingRules.CanCustomerRate(booking));

        booking.Status = BookingStatus.Cancelled;
        Assert.False(BookingRatingRules.CanCustomerRate(booking));

        booking.Status = BookingStatus.Completed;
        booking.Rating = new BookingRating { Stars = 4 };
        Assert.False(BookingRatingRules.CanCustomerRate(booking));
    }
}
