using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public interface IBookingStore
{
    Task<Booking?> FindByIdAsync(int bookingId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListByCustomerAsync(string customerUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListByProviderAsync(int providerProfileId, CancellationToken cancellationToken);

    /// <summary>
    /// Tracked accepted bookings, used to issue start codes when a slot window opens
    /// and to close jobs that were never started.
    /// </summary>
    Task<IReadOnlyList<Booking>> ListAcceptedForUpdateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Tracked accepted bookings of one customer, optionally limited to one service request.
    /// </summary>
    Task<IReadOnlyList<Booking>> ListAcceptedForCustomerAsync(
        string customerUserId,
        int? serviceRequestId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListAcceptedForProviderAsync(int providerProfileId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Booking>> ListUnpaidCompletedAsync(CancellationToken cancellationToken);

    Task<int?> FindProviderProfileIdAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// True when the customer has a completed booking whose offline payment is still unpaid.
    /// </summary>
    Task<bool> HasUnpaidCompletedBookingAsync(string customerUserId, CancellationToken cancellationToken);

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

    /// <summary>
    /// Records offline payment only when the booking is still completed and unpaid.
    /// </summary>
    Task<bool> TryMarkPaidAsync(int bookingId, string paidByUserId, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Stores <paramref name="otp"/> only when the booking is still accepted and has no start code.
    /// The tracked booking is refreshed either way, so it holds the code that was saved.
    /// </summary>
    Task<bool> IssueStartOtpIfMissingAsync(int bookingId, string otp, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the start code and resets failed attempts while the booking is still accepted.
    /// </summary>
    Task<bool> TryReplaceStartOtpAsync(int bookingId, string otp, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically counts one start-code attempt against <paramref name="expectedOtp"/>.
    /// Returns false when the attempts are used up or the code or status has changed.
    /// The tracked booking is refreshed either way.
    /// </summary>
    Task<bool> TryReserveStartOtpAttemptAsync(int bookingId, string expectedOtp, CancellationToken cancellationToken);

    Task AddStatusChangeAsync(BookingStatusChange statusChange, CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
