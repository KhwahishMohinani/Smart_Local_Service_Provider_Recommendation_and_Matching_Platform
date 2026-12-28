using Microsoft.EntityFrameworkCore;
using SmartService.Application.Bookings;
using SmartService.Application.Dashboard;
using SmartService.Application.Dashboard.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class AdminDashboardStore : IAdminDashboardStore
{
    private readonly ApplicationDbContext _dbContext;

    public AdminDashboardStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> CountCustomersAsync(CancellationToken cancellationToken)
    {
        return _dbContext.QueryCustomers().CountAsync(cancellationToken);
    }

    public Task<int> CountCustomersCreatedBetweenAsync(
        DateTime fromUtc,
        DateTime untilUtc,
        CancellationToken cancellationToken)
    {
        return _dbContext.QueryCustomers()
            .CountAsync(user => user.CreatedAtUtc >= fromUtc && user.CreatedAtUtc < untilUtc, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<VerificationStatus, int>> CountProvidersByStatusAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderProfiles
            .AsNoTracking()
            .GroupBy(profile => profile.VerificationStatus)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);
    }

    public Task<int> CountPendingRevisionsAsync(CancellationToken cancellationToken)
    {
        return _dbContext.ProviderProfileRevisions
            .CountAsync(revision => revision.Status == VerificationStatus.PendingVerification, cancellationToken);
    }

    public async Task<IReadOnlyList<PendingProviderResponse>> ListPendingProvidersAsync(
        int limit,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderProfiles
            .AsNoTracking()
            .Where(profile => profile.VerificationStatus == VerificationStatus.PendingVerification
                || (profile.Revision != null && profile.Revision.Status == VerificationStatus.PendingVerification))
            .OrderBy(profile => profile.SubmittedAtUtc)
            .ThenBy(profile => profile.Id)
            .Take(limit)
            .Select(profile => new PendingProviderResponse(
                profile.Id,
                profile.BusinessName,
                profile.Address,
                profile.IsResubmission,
                profile.SubmittedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountNonCancelledBookingsAsync(CancellationToken cancellationToken)
    {
        return QueryNonCancelledBookings().CountAsync(cancellationToken);
    }

    public Task<int> CountUnpaidCompletedBookingsAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Bookings
            .Where(BookingPaymentRules.IsUnpaidCompleted)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DashboardBooking>> ListNonCancelledBookingsBetweenAsync(
        DateTime fromLocal,
        DateTime untilLocal,
        CancellationToken cancellationToken)
    {
        return await QueryNonCancelledBookings()
            .Where(booking => booking.SlotStart >= fromLocal && booking.SlotStart < untilLocal)
            .Select(booking => new DashboardBooking(
                booking.ServiceId,
                booking.Service.Name,
                booking.Service.Category.Name,
                booking.SlotStart,
                booking.Price,
                booking.Status))
            .ToListAsync(cancellationToken);
    }

    private IQueryable<Booking> QueryNonCancelledBookings()
    {
        return _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.Status != BookingStatus.Cancelled);
    }
}
