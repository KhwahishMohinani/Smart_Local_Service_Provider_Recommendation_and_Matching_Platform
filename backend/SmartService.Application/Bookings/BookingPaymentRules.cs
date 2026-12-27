using System.Linq.Expressions;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public static class BookingPaymentRules
{
    /// <summary>
    /// An expression so the store can use the same rule in database queries.
    /// </summary>
    public static Expression<Func<Booking, bool>> IsUnpaidCompleted { get; } = booking =>
        booking.Status == BookingStatus.Completed
        && (booking.PaymentStatus == null || booking.PaymentStatus == BookingPaymentStatus.Unpaid);

    public static Func<Booking, bool> IsUnpaid { get; } = IsUnpaidCompleted.Compile();
}
