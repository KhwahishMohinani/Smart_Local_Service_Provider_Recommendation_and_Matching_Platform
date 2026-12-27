using SmartService.Application.Common;
using SmartService.Domain.Entities;

namespace SmartService.Application.Bookings;

public interface IBookingRatingStore
{
    /// <summary>
    /// Locks this provider's row until the current transaction ends and reloads the entity,
    /// so the average is updated from the latest stored value.
    /// </summary>
    Task LockAndReloadProviderAsync(ProviderProfile provider, CancellationToken cancellationToken);

    Task<bool> TryAddAsync(BookingRating rating, CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> ListStarsByProviderAsync(
        int providerProfileId,
        CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
