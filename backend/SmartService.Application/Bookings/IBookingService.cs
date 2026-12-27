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

    Task<BookingResponse> StartProviderBookingAsync(
        string providerUserId,
        int bookingId,
        StartBookingRequest request,
        CancellationToken cancellationToken);

    Task<BookingResponse> MarkProviderBookingPaidAsync(
        string providerUserId,
        int bookingId,
        CancellationToken cancellationToken);

    Task<BookingResponse> RegenerateCustomerStartOtpAsync(
        string customerUserId,
        int bookingId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<BookingResponse>> GetUnpaidCompletedBookingsAsync(CancellationToken cancellationToken);

    Task<BookingResponse> GetAdminBookingAsync(int bookingId, CancellationToken cancellationToken);

    Task<BookingResponse> MarkAdminBookingPaidAsync(
        string adminUserId,
        int bookingId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Issues start codes for accepted bookings whose start window is open.
    /// </summary>
    Task IssueDueStartOtpsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Cancels accepted bookings whose start window has closed and expires the request.
    /// </summary>
    Task ExpireMissedStartsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Same as <see cref="ExpireMissedStartsAsync"/>, limited to one customer's bookings
    /// and optionally to one service request.
    /// </summary>
    Task ExpireCustomerMissedStartsAsync(
        string customerUserId,
        int? serviceRequestId,
        CancellationToken cancellationToken);
}
