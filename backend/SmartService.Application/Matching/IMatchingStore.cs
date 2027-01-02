using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Matching;

public enum OfferExpiryGuard
{
    Any,
    MustBeUnexpired,
    MustBeExpired
}

public interface IMatchingStore
{
    /// <summary>
    /// Discards tracked entities, locks the request row for the current transaction and returns
    /// its latest state. Every matching change takes this lock before touching offers.
    /// </summary>
    Task<ServiceRequest?> LockRequestAsync(int requestId, CancellationToken cancellationToken);

    /// <summary>
    /// Atomically moves a Matching request in <paramref name="matchingRound"/> to Booked.
    /// Returns false when the request is no longer being matched in that round.
    /// </summary>
    Task<bool> TryBookRequestAsync(int requestId, int matchingRound, CancellationToken cancellationToken);

    /// <summary>
    /// Makes the next save write the request row, so a stale copy fails with a concurrency conflict.
    /// </summary>
    void MarkRequestChanged(ServiceRequest serviceRequest);

    Task<IReadOnlyList<MatchCandidate>> ListPendingCandidatesAsync(
        int requestId,
        int matchingRound,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProviderProfile>> ListTrackedCandidatesAsync(
        int serviceId,
        CancellationToken cancellationToken);

    Task AddCandidatesAsync(IEnumerable<MatchCandidate> candidates, CancellationToken cancellationToken);

    Task<ProviderProfile?> FindProviderByUserIdAsync(string userId, CancellationToken cancellationToken);

    Task<ProviderProfile?> FindProviderWithAvailabilityAsync(
        int providerProfileId,
        CancellationToken cancellationToken);

    Task AddOfferAsync(RequestOffer offer, CancellationToken cancellationToken);

    Task<RequestOffer?> FindLiveOfferForRequestAsync(int requestId, CancellationToken cancellationToken);

    Task<RequestOffer?> FindOfferForProviderAsync(
        int offerId,
        int providerProfileId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RequestOffer>> ListLiveOffersForProviderAsync(
        int providerProfileId,
        DateTime nowUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RequestOffer>> ListExpiredLiveOffersAsync(DateTime nowUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> ListMatchingRequestsPastDeadlineAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken);

    /// <summary>
    /// Moves every NoProviderFound request whose slot started at or before
    /// <paramref name="platformLocalNow"/> to Expired, and returns how many changed.
    /// </summary>
    Task<int> ExpireUnmatchedRequestsPastSlotAsync(
        DateTime platformLocalNow,
        CancellationToken cancellationToken);

    /// <summary>
    /// Atomically moves a live (Offered) offer to <paramref name="toStatus"/>. Returns false when
    /// another caller already changed it or the expiry guard does not hold, so exactly one of two
    /// racing callers wins.
    /// </summary>
    Task<bool> TryCloseOfferAsync(
        int offerId,
        RequestOfferStatus toStatus,
        DateTime nowUtc,
        OfferExpiryGuard guard,
        CancellationToken cancellationToken);

    /// <summary>
    /// Saves all pending changes including the booking. Returns false, without saving, when the
    /// provider already holds an active booking for the same slot.
    /// </summary>
    Task<bool> TryAddBookingAsync(Booking booking, CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    void ResetTracking();

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
