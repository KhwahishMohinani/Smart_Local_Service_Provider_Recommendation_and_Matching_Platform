using SmartService.Application.Bookings.Dtos;

namespace SmartService.Application.Bookings;

public interface IBookingRatingService
{
    Task<BookingResponse> RateCustomerBookingAsync(
        string customerUserId,
        int bookingId,
        RateBookingRequest request,
        CancellationToken cancellationToken);
}
