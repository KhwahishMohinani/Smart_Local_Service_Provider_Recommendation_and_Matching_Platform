using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public interface IBookingStore
{
    Task<Booking?> FindByIdAsync(int bookingId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListByCustomerAsync(string customerUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListByProviderAsync(int providerProfileId, CancellationToken cancellationToken);

    Task<int?> FindProviderProfileIdAsync(string userId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Atomically changes the status only if it is still <paramref name="fromStatus"/>,
    /// so a customer cancelling and a provider starting the job cannot both win.
    /// </summary>
    Task<bool> TryChangeStatusAsync(
        int bookingId,
        BookingStatus fromStatus,
        BookingStatus toStatus,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    Task AddStatusChangeAsync(BookingStatusChange statusChange, CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
