using SmartService.Application.Common;
using SmartService.Domain.Entities;

namespace SmartService.Application.Bookings;

public interface IBookingRatingStore
{
    /// <summary>Serializes rating updates for this provider until the current transaction ends.</summary>
    Task LockProviderAsync(ProviderProfile provider, CancellationToken cancellationToken);

    Task<bool> TryAddAsync(BookingRating rating, CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> ListStarsByProviderAsync(
        int providerProfileId,
        CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
