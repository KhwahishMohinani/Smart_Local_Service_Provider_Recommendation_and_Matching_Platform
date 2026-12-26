using SmartService.Application.Availability;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.Matching.Dtos;
using SmartService.Application.Recommendations;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Matching;

public sealed class MatchingService : IMatchingService
{
    private const int MaxWithdrawAttempts = 3;

    private readonly IMatchingStore _matchingStore;
    private readonly IBookingStore _bookingStore;
    private readonly IRecommendationService _recommendationService;
    private readonly IProviderAvailabilityChecker _availabilityChecker;
    private readonly IPlatformClock _clock;

    public MatchingService(
        IMatchingStore matchingStore,
        IBookingStore bookingStore,
        IRecommendationService recommendationService,
        IProviderAvailabilityChecker availabilityChecker,
        IPlatformClock clock)
    {
        _matchingStore = matchingStore;
        _bookingStore = bookingStore;
        _recommendationService = recommendationService;
        _availabilityChecker = availabilityChecker;
        _clock = clock;
    }

    public async Task StartMatchingAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        var slotStartUtc = _clock.ToUtc(SlotStart(serviceRequest));
        serviceRequest.MatchingRound += 1;
        serviceRequest.MatchingDeadlineUtc = MatchingTimeRules.MatchingDeadlineUtc(slotStartUtc);
        serviceRequest.Status = ServiceRequestStatus.Matching;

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
    }

    public async Task WithdrawLiveOfferAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        // The background job can expire the live offer and create the next one while the
        // customer is withdrawing, so re-read the live offer a few times before giving up.
        for (var attempt = 0; attempt < MaxWithdrawAttempts; attempt++)
        {
            var liveOffer = await _matchingStore.FindLiveOfferForRequestAsync(serviceRequest.Id, cancellationToken);
            if (liveOffer is null)
            {
                return;
            }

            if (await _matchingStore.TryCloseOfferAsync(
                    liveOffer.Id,
                    RequestOfferStatus.Withdrawn,
                    _clock.UtcNow,
                    OfferExpiryGuard.Any,
                    cancellationToken))
            {
                return;
            }

            var currentStatus = await _matchingStore.GetRequestStatusAsync(serviceRequest.Id, cancellationToken);
            if (currentStatus == ServiceRequestStatus.Booked)
            {
                throw new RequestValidationException(
                    "A provider has just accepted this request. Manage it from your bookings instead.");
            }
        }

        throw new RequestValidationException("The request is changing right now. Please try again.");
    }

    public async Task ResumeMatchingAsync(int requestId, CancellationToken cancellationToken)
    {
        _matchingStore.ResetTracking();
        var serviceRequest = await _matchingStore.FindRequestAsync(requestId, cancellationToken);
        if (serviceRequest is not null)
        {
            await OfferToNextCandidateAsync(serviceRequest, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ProviderOfferResponse>> GetOwnOffersAsync(
        string providerUserId,
        CancellationToken cancellationToken)
    {
        var provider = await GetRequiredProviderAsync(providerUserId, cancellationToken);
        var offers = await _matchingStore.ListLiveOffersForProviderAsync(provider.Id, _clock.UtcNow, cancellationToken);
        return offers.Select(ToOfferResponse).ToArray();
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
            if (!await _matchingStore.TryCloseOfferAsync(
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
            serviceRequest.Status = ServiceRequestStatus.Booked;

            if (await _matchingStore.TryAddBookingAsync(booking, cancellationToken))
            {
                await transaction.CommitAsync(cancellationToken);
                return await BookingMapper.LoadResponseAsync(
                    _bookingStore,
                    _clock,
                    booking.Id,
                    includeStartOtp: false,
                    cancellationToken);
            }
        }

        // The provider accepted another request for the same hour first. The rollback put this
        // offer back to Offered, so close it as declined and move on to the next provider.
        await PassOfferOnAsync(offer.Id, serviceRequest.Id, cancellationToken);

        throw new RequestValidationException(
            "You already have a booking at this time, so this request was passed to another provider.");
    }

    private async Task PassOfferOnAsync(int offerId, int serviceRequestId, CancellationToken cancellationToken)
    {
        _matchingStore.ResetTracking();
        if (await _matchingStore.TryCloseOfferAsync(
                offerId,
                RequestOfferStatus.Declined,
                _clock.UtcNow,
                OfferExpiryGuard.Any,
                cancellationToken))
        {
            await ResumeMatchingAsync(serviceRequestId, cancellationToken);
        }
    }

    public async Task DeclineOfferAsync(string providerUserId, int offerId, CancellationToken cancellationToken)
    {
        var provider = await GetRequiredProviderAsync(providerUserId, cancellationToken);
        var offer = await _matchingStore.FindOfferForProviderAsync(offerId, provider.Id, cancellationToken)
            ?? throw new ResourceNotFoundException("The request offer was not found.");

        if (!await _matchingStore.TryCloseOfferAsync(
                offer.Id,
                RequestOfferStatus.Declined,
                _clock.UtcNow,
                OfferExpiryGuard.MustBeUnexpired,
                cancellationToken))
        {
            throw new RequestValidationException("This request is no longer available.");
        }

        await ResumeMatchingAsync(offer.ServiceRequestId, cancellationToken);
    }

    public async Task ProcessDueWorkAsync(CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        foreach (var expiredOffer in await _matchingStore.ListExpiredLiveOffersAsync(now, cancellationToken))
        {
            if (await _matchingStore.TryCloseOfferAsync(
                    expiredOffer.Id,
                    RequestOfferStatus.Expired,
                    now,
                    OfferExpiryGuard.MustBeExpired,
                    cancellationToken))
            {
                await ResumeMatchingAsync(expiredOffer.ServiceRequestId, cancellationToken);
            }
        }

        foreach (var requestId in await _matchingStore.ListMatchingRequestsPastDeadlineAsync(now, cancellationToken))
        {
            _matchingStore.ResetTracking();
            var liveOffer = await _matchingStore.FindLiveOfferForRequestAsync(requestId, cancellationToken);
            if (liveOffer is not null
                && !await _matchingStore.TryCloseOfferAsync(
                    liveOffer.Id,
                    RequestOfferStatus.Expired,
                    now,
                    OfferExpiryGuard.Any,
                    cancellationToken))
            {
                continue;
            }

            var serviceRequest = await _matchingStore.FindRequestAsync(requestId, cancellationToken);
            if (serviceRequest?.Status == ServiceRequestStatus.Matching)
            {
                serviceRequest.Status = ServiceRequestStatus.NoProviderFound;
                await _matchingStore.SaveChangesAsync(cancellationToken);
            }
        }

        await _matchingStore.ExpireUnmatchedRequestsPastSlotAsync(_clock.LocalNow, cancellationToken);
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
            serviceRequest.Status = ServiceRequestStatus.NoProviderFound;
            await _matchingStore.SaveChangesAsync(cancellationToken);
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
            await _matchingStore.AddOfferAsync(
                new RequestOffer
                {
                    ServiceRequestId = serviceRequest.Id,
                    ProviderProfileId = candidate.ProviderProfileId,
                    MatchCandidateId = candidate.Id,
                    Status = RequestOfferStatus.Offered,
                    OfferedAtUtc = now,
                    ExpiresAtUtc = MatchingTimeRules.OfferExpiryUtc(now, deadline)
                },
                cancellationToken);
            await _matchingStore.SaveChangesAsync(cancellationToken);
            return;
        }

        serviceRequest.Status = ServiceRequestStatus.NoProviderFound;
        await _matchingStore.SaveChangesAsync(cancellationToken);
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

    private static ProviderOfferResponse ToOfferResponse(RequestOffer offer)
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
            DateTime.SpecifyKind(offer.OfferedAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(offer.ExpiresAtUtc, DateTimeKind.Utc));
    }
}
