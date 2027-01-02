using Microsoft.Extensions.Logging;
using SmartService.Application.Addresses;
using SmartService.Application.Availability;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.Matching.Dtos;
using SmartService.Application.Notifications;
using SmartService.Application.Recommendations;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Matching;

public sealed class MatchingService : IMatchingService
{
    private readonly IMatchingStore _matchingStore;
    private readonly IBookingStore _bookingStore;
    private readonly IRecommendationService _recommendationService;
    private readonly AddressCoordinateRefresh _addressCoordinateRefresh;
    private readonly IProviderAvailabilityChecker _availabilityChecker;
    private readonly IEmailNotificationService _notifications;
    private readonly IPlatformClock _clock;
    private readonly ILogger<MatchingService> _logger;

    public MatchingService(
        IMatchingStore matchingStore,
        IBookingStore bookingStore,
        IRecommendationService recommendationService,
        AddressCoordinateRefresh addressCoordinateRefresh,
        IProviderAvailabilityChecker availabilityChecker,
        IEmailNotificationService notifications,
        IPlatformClock clock,
        ILogger<MatchingService> logger)
    {
        _matchingStore = matchingStore;
        _bookingStore = bookingStore;
        _recommendationService = recommendationService;
        _addressCoordinateRefresh = addressCoordinateRefresh;
        _availabilityChecker = availabilityChecker;
        _notifications = notifications;
        _clock = clock;
        _logger = logger;
    }

    public async Task StartMatchingAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        await using var transaction = await _matchingStore.BeginTransactionAsync(cancellationToken);
        var slotStartUtc = _clock.ToUtc(SlotStart(serviceRequest));
        serviceRequest.MatchingRound += 1;
        serviceRequest.MatchingDeadlineUtc = MatchingTimeRules.MatchingDeadlineUtc(slotStartUtc);
        serviceRequest.Status = ServiceRequestStatus.Matching;

        await _addressCoordinateRefresh.RefreshForMatchingAsync(serviceRequest, cancellationToken);
        var ranked = await _recommendationService.RankAsync(serviceRequest, cancellationToken);
        var candidates = ranked
            .Select((provider, index) => new MatchCandidate
            {
                ServiceRequestId = serviceRequest.Id,
                ProviderProfileId = provider.ProviderId,
                MatchingRound = serviceRequest.MatchingRound,
                Rank = index + 1,
                MatchScore = provider.MatchScore,
                DistanceKm = (decimal)provider.DistanceKm,
                Reasons = BookingMapper.JoinReasons(provider.Reasons),
                Status = MatchCandidateStatus.Pending
            })
            .ToArray();

        await _matchingStore.AddCandidatesAsync(candidates, cancellationToken);
        await _matchingStore.SaveChangesAsync(cancellationToken);
        await OfferToNextCandidateAsync(serviceRequest, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task WithdrawLiveOfferAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        // The caller has already written the request row in this transaction, so no other
        // matching change can replace the live offer underneath this withdrawal.
        var liveOffer = await _matchingStore.FindLiveOfferForRequestAsync(serviceRequest.Id, cancellationToken);
        if (liveOffer is null)
        {
            return;
        }

        if (!await _matchingStore.TryCloseOfferAsync(
                liveOffer.Id,
                RequestOfferStatus.Withdrawn,
                _clock.UtcNow,
                OfferExpiryGuard.Any,
                cancellationToken))
        {
            throw new RequestValidationException("The request is changing right now. Please try again.");
        }
    }

    public async Task ResumeMatchingAsync(int requestId, CancellationToken cancellationToken)
    {
        await using var transaction = await _matchingStore.BeginTransactionAsync(cancellationToken);
        var serviceRequest = await _matchingStore.LockRequestAsync(requestId, cancellationToken);
        if (serviceRequest is not null)
        {
            await OfferToNextCandidateAsync(serviceRequest, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ProviderOfferResponse>> GetOwnOffersAsync(
        string providerUserId,
        CancellationToken cancellationToken)
    {
        var provider = await GetRequiredProviderAsync(providerUserId, cancellationToken);
        var now = _clock.UtcNow;
        var offers = await _matchingStore.ListLiveOffersForProviderAsync(provider.Id, now, cancellationToken);
        return offers.Select(offer => ToOfferResponse(offer, now)).ToArray();
    }

    public async Task<BookingResponse> AcceptOfferAsync(
        string providerUserId,
        int offerId,
        CancellationToken cancellationToken)
    {
        var provider = await GetRequiredProviderAsync(providerUserId, cancellationToken);
        var offer = await _matchingStore.FindOfferForProviderAsync(offerId, provider.Id, cancellationToken)
            ?? throw new ResourceNotFoundException("The request offer was not found.");
        var serviceRequest = offer.ServiceRequest;
        var now = _clock.UtcNow;
        var slotStart = SlotStart(serviceRequest);

        // The provider's hours or time off may have changed since the offer was made.
        // An already-expired offer falls through so it is reported as no longer available.
        if (offer.ExpiresAtUtc > now)
        {
            var current = await _matchingStore.FindProviderWithAvailabilityAsync(provider.Id, cancellationToken);
            if (current is null || !await _availabilityChecker.IsFreeAsync(current, slotStart, cancellationToken))
            {
                await PassOfferOnAsync(offer.Id, serviceRequest.Id, cancellationToken);
                throw new RequestValidationException(
                    "This slot is no longer in your availability, so this request was passed to another provider.");
            }
        }

        await using (var transaction = await _matchingStore.BeginTransactionAsync(cancellationToken))
        {
            if (!await _matchingStore.TryBookRequestAsync(
                    serviceRequest.Id,
                    offer.MatchCandidate.MatchingRound,
                    cancellationToken)
                || !await _matchingStore.TryCloseOfferAsync(
                    offer.Id,
                    RequestOfferStatus.Accepted,
                    now,
                    OfferExpiryGuard.MustBeUnexpired,
                    cancellationToken))
            {
                throw new RequestValidationException("This request is no longer available.");
            }

            var booking = new Booking
            {
                ServiceRequestId = serviceRequest.Id,
                CustomerUserId = serviceRequest.CustomerUserId,
                ProviderProfileId = provider.Id,
                ServiceId = serviceRequest.ServiceId,
                SlotStart = slotStart,
                SlotEnd = slotStart + MatchingTimeRules.SlotLength,
                Price = serviceRequest.Service.CustomerPrice,
                MatchScore = offer.MatchCandidate.MatchScore,
                MatchReasons = offer.MatchCandidate.Reasons,
                Status = BookingStatus.Accepted,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
                StatusChanges =
                [
                    new BookingStatusChange
                    {
                        FromStatus = null,
                        ToStatus = BookingStatus.Accepted,
                        ChangedByUserId = providerUserId,
                        ChangedAtUtc = now
                    }
                ]
            };

            if (await _matchingStore.TryAddBookingAsync(booking, cancellationToken))
            {
                await _notifications.BookingConfirmedAsync(booking, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return await BookingMapper.LoadResponseAsync(
                    _bookingStore,
                    _clock,
                    booking.Id,
                    isCustomerView: false,
                    cancellationToken);
            }
        }

        // The provider accepted another request for the same hour first. The rollback put this
        // offer back to Offered, so close it as declined and move on to the next provider.
        await PassOfferOnAsync(offer.Id, serviceRequest.Id, cancellationToken);

        throw new RequestValidationException(
            "You already have a booking at this time, so this request was passed to another provider.");
    }

    private Task PassOfferOnAsync(int offerId, int serviceRequestId, CancellationToken cancellationToken)
    {
        return TryCloseAndPassOnAsync(
            offerId,
            serviceRequestId,
            RequestOfferStatus.Declined,
            _clock.UtcNow,
            OfferExpiryGuard.Any,
            cancellationToken);
    }

    /// <summary>
    /// Closes the offer and creates the next one in one transaction, so a failure leaves the
    /// original offer live instead of a request that is matching with nobody to answer it.
    /// </summary>
    private async Task<bool> TryCloseAndPassOnAsync(
        int offerId,
        int serviceRequestId,
        RequestOfferStatus toStatus,
        DateTime nowUtc,
        OfferExpiryGuard guard,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _matchingStore.BeginTransactionAsync(cancellationToken);
        var serviceRequest = await _matchingStore.LockRequestAsync(serviceRequestId, cancellationToken);
        if (serviceRequest is null
            || !await _matchingStore.TryCloseOfferAsync(offerId, toStatus, nowUtc, guard, cancellationToken))
        {
            return false;
        }

        await OfferToNextCandidateAsync(serviceRequest, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task DeclineOfferAsync(string providerUserId, int offerId, CancellationToken cancellationToken)
    {
        var provider = await GetRequiredProviderAsync(providerUserId, cancellationToken);
        var offer = await _matchingStore.FindOfferForProviderAsync(offerId, provider.Id, cancellationToken)
            ?? throw new ResourceNotFoundException("The request offer was not found.");

        if (!await TryCloseAndPassOnAsync(
                offer.Id,
                offer.ServiceRequestId,
                RequestOfferStatus.Declined,
                _clock.UtcNow,
                OfferExpiryGuard.MustBeUnexpired,
                cancellationToken))
        {
            throw new RequestValidationException("This request is no longer available.");
        }
    }

    public async Task ProcessDueWorkAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        foreach (var expiredOffer in await _matchingStore.ListExpiredLiveOffersAsync(now, cancellationToken))
        {
            try
            {
                await TryCloseAndPassOnAsync(
                    expiredOffer.Id,
                    expiredOffer.ServiceRequestId,
                    RequestOfferStatus.Expired,
                    now,
                    OfferExpiryGuard.MustBeExpired,
                    cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(exception, "Could not expire offer {OfferId}", expiredOffer.Id);
                _matchingStore.ResetTracking();
            }
        }

        foreach (var requestId in await _matchingStore.ListMatchingRequestsPastDeadlineAsync(now, cancellationToken))
        {
            try
            {
                await EndMatchingPastDeadlineAsync(requestId, now, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(exception, "Could not end matching for request {RequestId}", requestId);
                _matchingStore.ResetTracking();
            }
        }

        try
        {
            await _matchingStore.ExpireUnmatchedRequestsPastSlotAsync(_clock.LocalNow, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Could not expire unmatched requests past their slot");
            _matchingStore.ResetTracking();
        }
    }

    private async Task EndMatchingPastDeadlineAsync(int requestId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        await using var transaction = await _matchingStore.BeginTransactionAsync(cancellationToken);
        var serviceRequest = await _matchingStore.LockRequestAsync(requestId, cancellationToken);
        if (serviceRequest is not { Status: ServiceRequestStatus.Matching } || serviceRequest.MatchingDeadlineUtc > nowUtc)
        {
            return;
        }

        var liveOffer = await _matchingStore.FindLiveOfferForRequestAsync(requestId, cancellationToken);
        if (liveOffer is not null
            && !await _matchingStore.TryCloseOfferAsync(
                liveOffer.Id,
                RequestOfferStatus.Expired,
                nowUtc,
                OfferExpiryGuard.Any,
                cancellationToken))
        {
            return;
        }

        await MarkNoProviderFoundAsync(serviceRequest, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task MarkNoProviderFoundAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        serviceRequest.Status = ServiceRequestStatus.NoProviderFound;
        await _matchingStore.SaveChangesAsync(cancellationToken);
        await _notifications.NoProviderFoundAsync(serviceRequest, cancellationToken);
    }

    private async Task OfferToNextCandidateAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        if (serviceRequest.Status != ServiceRequestStatus.Matching)
        {
            return;
        }

        var now = _clock.UtcNow;
        var deadline = serviceRequest.MatchingDeadlineUtc ?? now;
        if (!MatchingTimeRules.CanStillOffer(now, deadline))
        {
            await MarkNoProviderFoundAsync(serviceRequest, cancellationToken);
            return;
        }

        var slotStart = SlotStart(serviceRequest);
        var candidates = await _matchingStore.ListPendingCandidatesAsync(
            serviceRequest.Id,
            serviceRequest.MatchingRound,
            cancellationToken);

        foreach (var candidate in candidates)
        {
            var provider = await _matchingStore.FindProviderWithAvailabilityAsync(
                candidate.ProviderProfileId,
                cancellationToken);
            var stillEligible = provider is not null
                && provider.OfferedServices.Any(offered => offered.ServiceId == serviceRequest.ServiceId && offered.IsActive)
                && await _availabilityChecker.IsFreeAsync(provider, slotStart, cancellationToken);

            if (!stillEligible)
            {
                candidate.Status = MatchCandidateStatus.Skipped;
                continue;
            }

            candidate.Status = MatchCandidateStatus.Offered;
            var offer = new RequestOffer
            {
                ServiceRequestId = serviceRequest.Id,
                ProviderProfileId = candidate.ProviderProfileId,
                MatchCandidateId = candidate.Id,
                Status = RequestOfferStatus.Offered,
                OfferedAtUtc = now,
                ExpiresAtUtc = MatchingTimeRules.OfferExpiryUtc(now, deadline)
            };
            await _matchingStore.AddOfferAsync(offer, cancellationToken);
            _matchingStore.MarkRequestChanged(serviceRequest);
            await _matchingStore.SaveChangesAsync(cancellationToken);
            await _notifications.OfferCreatedAsync(offer, provider!.UserId, cancellationToken);
            return;
        }

        await MarkNoProviderFoundAsync(serviceRequest, cancellationToken);
    }

    private async Task<ProviderProfile> GetRequiredProviderAsync(string providerUserId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(providerUserId))
        {
            throw new ForbiddenAccessException("The current provider could not be identified.");
        }

        return await _matchingStore.FindProviderByUserIdAsync(providerUserId, cancellationToken)
            ?? throw new ResourceNotFoundException("The provider profile was not found.");
    }

    private static DateTime SlotStart(ServiceRequest serviceRequest) =>
        serviceRequest.PreferredDate.ToDateTime(serviceRequest.PreferredTime);

    private static ProviderOfferResponse ToOfferResponse(RequestOffer offer, DateTime nowUtc)
    {
        var serviceRequest = offer.ServiceRequest;
        return new ProviderOfferResponse(
            offer.Id,
            serviceRequest.Id,
            serviceRequest.Service.Name,
            serviceRequest.Service.Category.Name,
            serviceRequest.Description,
            serviceRequest.Address,
            Math.Round(offer.MatchCandidate.DistanceKm, 1),
            serviceRequest.PreferredDate,
            serviceRequest.PreferredTime,
            serviceRequest.Service.CustomerPrice,
            offer.OfferedAtUtc,
            offer.ExpiresAtUtc,
            Math.Max(0, (int)Math.Ceiling((offer.ExpiresAtUtc - nowUtc).TotalSeconds)));
    }
}
