using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public static class BookingRatingRules
{
    public static bool CanCustomerRate(Booking booking)
    {
        return booking.Status == BookingStatus.Completed
            && booking.PaymentStatus == BookingPaymentStatus.Paid
            && booking.Rating is null;
    }

    public static bool HasValidStars(int stars)
    {
        return stars is >= BookingRating.MinStars and <= BookingRating.MaxStars;
    }

    public static string? NormalizeComment(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            return null;
        }

        return comment.Trim();
    }

    public static bool CommentFitsLimit(string? normalizedComment)
    {
        return normalizedComment is null || normalizedComment.Length <= BookingRating.CommentMaxLength;
    }

    public static decimal AverageStars(IReadOnlyList<int> stars)
    {
        if (stars.Count == 0)
        {
            return 0;
        }

        return Math.Round((decimal)stars.Average(), 2, MidpointRounding.AwayFromZero);
    }
}
