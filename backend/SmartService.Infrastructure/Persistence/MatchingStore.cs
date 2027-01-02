using Microsoft.EntityFrameworkCore;
using SmartService.Application.Common;
using SmartService.Application.Matching;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class MatchingStore : IMatchingStore
{
    private readonly ApplicationDbContext _dbContext;

    public MatchingStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceRequest?> LockRequestAsync(int requestId, CancellationToken cancellationToken)
    {
        ResetTracking();

        // Rewriting the status with its own value takes the row lock and moves the RowVersion on.
        var updatedRows = await _dbContext.ServiceRequests
            .Where(serviceRequest => serviceRequest.Id == requestId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(serviceRequest => serviceRequest.Status, serviceRequest => serviceRequest.Status),
                cancellationToken);
        if (updatedRows == 0)
        {
            return null;
        }

        return await _dbContext.ServiceRequests
            .Include(serviceRequest => serviceRequest.Service)
            .ThenInclude(service => service.Category)
            .FirstOrDefaultAsync(serviceRequest => serviceRequest.Id == requestId, cancellationToken);
    }

    public async Task<bool> TryBookRequestAsync(int requestId, int matchingRound, CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.ServiceRequests
            .Where(serviceRequest =>
                serviceRequest.Id == requestId
                && serviceRequest.Status == ServiceRequestStatus.Matching
                && serviceRequest.MatchingRound == matchingRound)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(serviceRequest => serviceRequest.Status, ServiceRequestStatus.Booked),
                cancellationToken);
        if (updatedRows == 0)
        {
            return false;
        }

        var tracked = _dbContext.FindTracked<ServiceRequest>(serviceRequest => serviceRequest.Id == requestId);
        if (tracked is not null)
        {
            var rowVersion = await _dbContext.ServiceRequests
                .AsNoTracking()
                .Where(serviceRequest => serviceRequest.Id == requestId)
                .Select(serviceRequest => serviceRequest.RowVersion)
                .SingleAsync(cancellationToken);
            tracked.SyncTrackedValue(serviceRequest => serviceRequest.Status, ServiceRequestStatus.Booked);
            tracked.SyncTrackedValue(serviceRequest => serviceRequest.RowVersion, rowVersion);
        }

        return true;
    }

    public void MarkRequestChanged(ServiceRequest serviceRequest)
    {
        _dbContext.MarkRequestChanged(serviceRequest);
    }

    public async Task<IReadOnlyList<ProviderProfile>> ListTrackedCandidatesAsync(
        int serviceId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderProfiles
            .Where(profile =>
                profile.VerificationStatus == VerificationStatus.Verified
                && profile.IsActive
                && profile.IsAvailable
                && profile.OfferedServices.Any(offered => offered.ServiceId == serviceId && offered.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MatchCandidate>> ListPendingCandidatesAsync(
        int requestId,
        int matchingRound,
        CancellationToken cancellationToken)
    {
        return await _dbContext.MatchCandidates
            .Where(candidate =>
                candidate.ServiceRequestId == requestId
                && candidate.MatchingRound == matchingRound
                && candidate.Status == MatchCandidateStatus.Pending)
            .OrderBy(candidate => candidate.Rank)
            .ToListAsync(cancellationToken);
    }

    public Task AddCandidatesAsync(IEnumerable<MatchCandidate> candidates, CancellationToken cancellationToken)
    {
        return _dbContext.MatchCandidates.AddRangeAsync(candidates, cancellationToken);
    }

    public Task<ProviderProfile?> FindProviderByUserIdAsync(string userId, CancellationToken cancellationToken)
    {
        return _dbContext.ProviderProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);
    }

    public Task<ProviderProfile?> FindProviderWithAvailabilityAsync(
        int providerProfileId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ProviderProfiles
            .AsNoTracking()
            .Include(profile => profile.OfferedServices)
            .Include(profile => profile.WorkingHours)
            .Include(profile => profile.TimeOff)
            .AsSplitQuery()
            .FirstOrDefaultAsync(profile => profile.Id == providerProfileId, cancellationToken);
    }

    public async Task AddOfferAsync(RequestOffer offer, CancellationToken cancellationToken)
    {
        await _dbContext.RequestOffers.AddAsync(offer, cancellationToken);
    }

    public Task<RequestOffer?> FindLiveOfferForRequestAsync(int requestId, CancellationToken cancellationToken)
    {
        return _dbContext.RequestOffers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                offer => offer.ServiceRequestId == requestId && offer.Status == RequestOfferStatus.Offered,
                cancellationToken);
    }

    public Task<RequestOffer?> FindOfferForProviderAsync(
        int offerId,
        int providerProfileId,
        CancellationToken cancellationToken)
    {
        return QueryOffersWithDetails()
            .FirstOrDefaultAsync(
                offer => offer.Id == offerId && offer.ProviderProfileId == providerProfileId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<RequestOffer>> ListLiveOffersForProviderAsync(
        int providerProfileId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        return await QueryOffersWithDetails()
            .AsNoTracking()
            .Where(offer =>
                offer.ProviderProfileId == providerProfileId
                && offer.Status == RequestOfferStatus.Offered
                && offer.ExpiresAtUtc > nowUtc)
            .OrderBy(offer => offer.ExpiresAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RequestOffer>> ListExpiredLiveOffersAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        return await _dbContext.RequestOffers
            .AsNoTracking()
            .Where(offer => offer.Status == RequestOfferStatus.Offered && offer.ExpiresAtUtc <= nowUtc)
            .OrderBy(offer => offer.ExpiresAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<int>> ListMatchingRequestsPastDeadlineAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(serviceRequest =>
                serviceRequest.Status == ServiceRequestStatus.Matching
                && serviceRequest.MatchingDeadlineUtc <= nowUtc)
            .Select(serviceRequest => serviceRequest.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<int> ExpireUnmatchedRequestsPastSlotAsync(
        DateTime platformLocalNow,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(platformLocalNow);
        var timeOfDay = TimeOnly.FromDateTime(platformLocalNow);

        return _dbContext.ServiceRequests
            .Where(serviceRequest =>
                serviceRequest.Status == ServiceRequestStatus.NoProviderFound
                && (serviceRequest.PreferredDate < today
                    || (serviceRequest.PreferredDate == today && serviceRequest.PreferredTime <= timeOfDay)))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(serviceRequest => serviceRequest.Status, ServiceRequestStatus.Expired),
                cancellationToken);
    }

    public async Task<bool> TryCloseOfferAsync(
        int offerId,
        RequestOfferStatus toStatus,
        DateTime nowUtc,
        OfferExpiryGuard guard,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.RequestOffers
            .Where(offer => offer.Id == offerId && offer.Status == RequestOfferStatus.Offered);
        query = guard switch
        {
            OfferExpiryGuard.MustBeUnexpired => query.Where(offer => offer.ExpiresAtUtc > nowUtc),
            OfferExpiryGuard.MustBeExpired => query.Where(offer => offer.ExpiresAtUtc <= nowUtc),
            _ => query
        };

        var updatedRows = await query.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(offer => offer.Status, toStatus)
                .SetProperty(offer => offer.ClosedAtUtc, nowUtc),
            cancellationToken);
        if (updatedRows == 0)
        {
            return false;
        }

        var tracked = _dbContext.FindTracked<RequestOffer>(offer => offer.Id == offerId);
        if (tracked is not null)
        {
            tracked.SyncTrackedValue(offer => offer.Status, toStatus);
            tracked.SyncTrackedValue(offer => offer.ClosedAtUtc, nowUtc);
        }

        return true;
    }

    public async Task<bool> TryAddBookingAsync(Booking booking, CancellationToken cancellationToken)
    {
        await _dbContext.Bookings.AddAsync(booking, cancellationToken);
        try
        {
            await _dbContext.SaveChangesOrConflictAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (SqlErrors.IsUniqueViolation(exception))
        {
            return false;
        }
    }

    public Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return EfStoreTransaction.BeginAsync(_dbContext, cancellationToken);
    }

    public void ResetTracking()
    {
        _dbContext.ChangeTracker.Clear();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesOrConflictAsync(cancellationToken);
    }

    private IQueryable<RequestOffer> QueryOffersWithDetails()
    {
        return _dbContext.RequestOffers
            .Include(offer => offer.MatchCandidate)
            .Include(offer => offer.ServiceRequest)
            .ThenInclude(serviceRequest => serviceRequest.Service)
            .ThenInclude(service => service.Category);
    }
}
