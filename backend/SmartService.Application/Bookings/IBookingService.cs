using SmartService.Application.Bookings.Dtos;

namespace SmartService.Application.Bookings;

public interface IBookingService
{
    Task<IReadOnlyList<BookingResponse>> GetCustomerBookingsAsync(
        string customerUserId,
        CancellationToken cancellationToken);

    Task<BookingResponse> CancelCustomerBookingAsync(
        string customerUserId,
        int bookingId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<BookingResponse>> GetProviderBookingsAsync(
        string providerUserId,
        CancellationToken cancellationToken);

    Task<BookingResponse> UpdateProviderBookingStatusAsync(
        string providerUserId,
        int bookingId,
        UpdateBookingStatusRequest request,
        CancellationToken cancellationToken);
}
