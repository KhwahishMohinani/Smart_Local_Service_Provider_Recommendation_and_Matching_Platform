using Microsoft.EntityFrameworkCore;
using SmartService.Application.Bookings;
using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class BookingStore : IBookingStore
{
    private readonly ApplicationDbContext _dbContext;

    public BookingStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Booking?> FindByIdAsync(int bookingId, CancellationToken cancellationToken)
    {
        return QueryBookings().FirstOrDefaultAsync(booking => booking.Id == bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListByCustomerAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        return await QueryBookings()
            .AsNoTracking()
            .Where(booking => booking.CustomerUserId == customerUserId)
            .OrderByDescending(booking => booking.SlotStart)
            .ThenByDescending(booking => booking.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListByProviderAsync(
        int providerProfileId,
        CancellationToken cancellationToken)
    {
        return await QueryBookings()
            .AsNoTracking()
            .Where(booking => booking.ProviderProfileId == providerProfileId)
            .OrderByDescending(booking => booking.SlotStart)
            .ThenByDescending(booking => booking.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListAcceptedForUpdateAsync(CancellationToken cancellationToken)
    {
        return await QueryAcceptedForUpdate().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListAcceptedForCustomerAsync(
        string customerUserId,
        int? serviceRequestId,
        CancellationToken cancellationToken)
    {
        var query = QueryAcceptedForUpdate().Where(booking => booking.CustomerUserId == customerUserId);
        if (serviceRequestId is not null)
        {
            query = query.Where(booking => booking.ServiceRequestId == serviceRequestId);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListAcceptedForProviderAsync(
        int providerProfileId,
        CancellationToken cancellationToken)
    {
        return await QueryAcceptedForUpdate()
            .Where(booking => booking.ProviderProfileId == providerProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListUnpaidCompletedAsync(CancellationToken cancellationToken)
    {
        return await QueryBookings()
            .AsNoTracking()
            .Where(BookingPaymentRules.IsUnpaidCompleted)
            .OrderByDescending(booking => booking.UpdatedAtUtc)
            .ThenByDescending(booking => booking.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasUnpaidCompletedBookingAsync(string customerUserId, CancellationToken cancellationToken)
    {
        return _dbContext.Bookings
            .Where(BookingPaymentRules.IsUnpaidCompleted)
            .AnyAsync(booking => booking.CustomerUserId == customerUserId, cancellationToken);
    }

    public async Task<int?> FindProviderProfileIdAsync(string userId, CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderProfiles
            .AsNoTracking()
            .Where(profile => profile.UserId == userId)
            .Select(profile => (int?)profile.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToArray();
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName, cancellationToken);
    }

    public async Task<bool> TryChangeStatusAsync(
        int bookingId,
        BookingStatus fromStatus,
        BookingStatus toStatus,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.Bookings
            .Where(booking => booking.Id == bookingId && booking.Status == fromStatus)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(booking => booking.Status, toStatus)
                    .SetProperty(booking => booking.UpdatedAtUtc, nowUtc),
                cancellationToken);
        if (updatedRows == 0)
        {
            return false;
        }

        var tracked = _dbContext.FindTracked<Booking>(booking => booking.Id == bookingId);
        if (tracked is not null)
        {
            tracked.SyncTrackedValue(booking => booking.Status, toStatus);
            tracked.SyncTrackedValue(booking => booking.UpdatedAtUtc, nowUtc);
        }

        return true;
    }

    public async Task<bool> TryMarkPaidAsync(
        int bookingId,
        string paidByUserId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.Bookings
            .Where(BookingPaymentRules.IsUnpaidCompleted)
            .Where(booking => booking.Id == bookingId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(booking => booking.PaymentStatus, BookingPaymentStatus.Paid)
                    .SetProperty(booking => booking.PaidAtUtc, nowUtc)
                    .SetProperty(booking => booking.PaidByUserId, paidByUserId)
                    .SetProperty(booking => booking.UpdatedAtUtc, nowUtc),
                cancellationToken);
        if (updatedRows == 0)
        {
            return false;
        }

        var tracked = _dbContext.FindTracked<Booking>(booking => booking.Id == bookingId);
        if (tracked is not null)
        {
            tracked.SyncTrackedValue(booking => booking.PaymentStatus, BookingPaymentStatus.Paid);
            tracked.SyncTrackedValue(booking => booking.PaidAtUtc, nowUtc);
            tracked.SyncTrackedValue(booking => booking.PaidByUserId, paidByUserId);
            tracked.SyncTrackedValue(booking => booking.UpdatedAtUtc, nowUtc);
        }

        return true;
    }

    public async Task<bool> IssueStartOtpIfMissingAsync(int bookingId, string otp, CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.Bookings
            .Where(booking => booking.Id == bookingId
                && booking.Status == BookingStatus.Accepted
                && booking.StartOtp == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(booking => booking.StartOtp, otp)
                    .SetProperty(booking => booking.StartOtpFailedAttempts, 0),
                cancellationToken);

        await SyncTrackedStartStateAsync(bookingId, cancellationToken);
        return updatedRows == 1;
    }

    public async Task<bool> TryReplaceStartOtpAsync(int bookingId, string otp, CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.Bookings
            .Where(booking => booking.Id == bookingId && booking.Status == BookingStatus.Accepted)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(booking => booking.StartOtp, otp)
                    .SetProperty(booking => booking.StartOtpFailedAttempts, 0),
                cancellationToken);

        await SyncTrackedStartStateAsync(bookingId, cancellationToken);
        return updatedRows == 1;
    }

    public async Task<bool> TryReserveStartOtpAttemptAsync(
        int bookingId,
        string expectedOtp,
        CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.Bookings
            .Where(booking => booking.Id == bookingId
                && booking.Status == BookingStatus.Accepted
                && booking.StartOtp == expectedOtp
                && booking.StartOtpFailedAttempts < BookingStartRules.MaxFailedAttempts)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    booking => booking.StartOtpFailedAttempts,
                    booking => booking.StartOtpFailedAttempts + 1),
                cancellationToken);

        await SyncTrackedStartStateAsync(bookingId, cancellationToken);
        return updatedRows == 1;
    }

    public async Task AddStatusChangeAsync(BookingStatusChange statusChange, CancellationToken cancellationToken)
    {
        await _dbContext.BookingStatusChanges.AddAsync(statusChange, cancellationToken);
    }

    public Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return EfStoreTransaction.BeginAsync(_dbContext, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesOrConflictAsync(cancellationToken);
    }

    private async Task SyncTrackedStartStateAsync(int bookingId, CancellationToken cancellationToken)
    {
        var tracked = _dbContext.FindTracked<Booking>(booking => booking.Id == bookingId);
        if (tracked is null)
        {
            return;
        }

        var stored = await _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.Id == bookingId)
            .Select(booking => new { booking.Status, booking.StartOtp, booking.StartOtpFailedAttempts })
            .FirstOrDefaultAsync(cancellationToken);
        if (stored is null)
        {
            return;
        }

        tracked.SyncTrackedValue(booking => booking.Status, stored.Status);
        tracked.SyncTrackedValue(booking => booking.StartOtp, stored.StartOtp);
        tracked.SyncTrackedValue(booking => booking.StartOtpFailedAttempts, stored.StartOtpFailedAttempts);
    }

    private IQueryable<Booking> QueryAcceptedForUpdate()
    {
        return _dbContext.Bookings
            .Include(booking => booking.ServiceRequest)
            .Where(booking => booking.Status == BookingStatus.Accepted);
    }

    private IQueryable<Booking> QueryBookings()
    {
        return _dbContext.Bookings
            .Include(booking => booking.Service)
            .ThenInclude(service => service.Category)
            .Include(booking => booking.ServiceRequest)
            .Include(booking => booking.ProviderProfile)
            .Include(booking => booking.StatusChanges)
            .Include(booking => booking.Rating)
            .AsSplitQuery();
    }
}
