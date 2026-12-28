using SmartService.Application.Dashboard.Dtos;
using SmartService.Domain.Enums;

namespace SmartService.Application.Dashboard;

public interface IAdminDashboardStore
{
    Task<int> CountCustomersAsync(CancellationToken cancellationToken);

    Task<int> CountCustomersCreatedBetweenAsync(DateTime fromUtc, DateTime untilUtc, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<VerificationStatus, int>> CountProvidersByStatusAsync(CancellationToken cancellationToken);

    Task<int> CountPendingRevisionsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<PendingProviderResponse>> ListPendingProvidersAsync(int limit, CancellationToken cancellationToken);

    Task<int> CountNonCancelledBookingsAsync(CancellationToken cancellationToken);

    Task<int> CountUnpaidCompletedBookingsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Non-cancelled bookings whose platform-local slot starts in [fromLocal, untilLocal).
    /// </summary>
    Task<IReadOnlyList<DashboardBooking>> ListNonCancelledBookingsBetweenAsync(
        DateTime fromLocal,
        DateTime untilLocal,
        CancellationToken cancellationToken);
}

public sealed record DashboardBooking(
    int ServiceId,
    string ServiceName,
    string CategoryName,
    DateTime SlotStart,
    decimal Price,
    BookingStatus Status);
