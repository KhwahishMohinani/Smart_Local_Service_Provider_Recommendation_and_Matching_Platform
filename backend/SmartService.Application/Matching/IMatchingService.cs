using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Matching.Dtos;
using SmartService.Domain.Entities;

namespace SmartService.Application.Matching;

public interface IMatchingService
{
    /// <summary>
    /// Ranks providers for a saved request and offers it to the first one who is free.
    /// </summary>
    Task StartMatchingAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken);

    /// <summary>
    /// Withdraws the live offer while the customer edits or cancels the request. Call it inside
    /// a transaction that has already written the request row.
    /// </summary>
    Task WithdrawLiveOfferAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken);

    /// <summary>
    /// Continues down the saved ranking after a provider cancels an accepted booking.
    /// </summary>
    Task ResumeMatchingAsync(int requestId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProviderOfferResponse>> GetOwnOffersAsync(
        string providerUserId,
        CancellationToken cancellationToken);

    Task<BookingResponse> AcceptOfferAsync(string providerUserId, int offerId, CancellationToken cancellationToken);

    Task DeclineOfferAsync(string providerUserId, int offerId, CancellationToken cancellationToken);

    /// <summary>
    /// Expires offers past their deadline and closes requests past the confirmation cutoff.
    /// </summary>
    Task ProcessDueWorkAsync(CancellationToken cancellationToken);
}
