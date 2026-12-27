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
        return await _dbContext.Bookings
            .Include(booking => booking.ServiceRequest)
            .Where(booking => booking.Status == BookingStatus.Accepted)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Booking>> ListUnpaidCompletedAsync(CancellationToken cancellationToken)
    {
        return await QueryBookings()
            .AsNoTracking()
            .Where(booking =>
                booking.Status == BookingStatus.Completed
                && (booking.PaymentStatus == null || booking.PaymentStatus == BookingPaymentStatus.Unpaid))
            .OrderByDescending(booking => booking.UpdatedAtUtc)
            .ThenByDescending(booking => booking.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasUnpaidCompletedBookingAsync(string customerUserId, CancellationToken cancellationToken)
    {
        return _dbContext.Bookings.AnyAsync(
            booking => booking.CustomerUserId == customerUserId
                && booking.Status == BookingStatus.Completed
                && (booking.PaymentStatus == null || booking.PaymentStatus == BookingPaymentStatus.Unpaid),
            cancellationToken);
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

        var tracked = _dbContext.ChangeTracker.Entries<Booking>()
            .FirstOrDefault(entry => entry.Entity.Id == bookingId);
        if (tracked is not null)
        {
            tracked.Property(booking => booking.Status).CurrentValue = toStatus;
            tracked.Property(booking => booking.Status).OriginalValue = toStatus;
            tracked.Property(booking => booking.UpdatedAtUtc).CurrentValue = nowUtc;
            tracked.Property(booking => booking.UpdatedAtUtc).OriginalValue = nowUtc;
        }

        return true;
    }

    public async Task<bool> TryMarkPaidAsync(int bookingId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var updatedRows = await _dbContext.Bookings
            .Where(booking => booking.Id == bookingId
                && booking.Status == BookingStatus.Completed
                && (booking.PaymentStatus == null || booking.PaymentStatus == BookingPaymentStatus.Unpaid))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(booking => booking.PaymentStatus, BookingPaymentStatus.Paid)
                    .SetProperty(booking => booking.PaidAtUtc, nowUtc)
                    .SetProperty(booking => booking.UpdatedAtUtc, nowUtc),
                cancellationToken);
        if (updatedRows == 0)
        {
            return false;
        }

        var tracked = _dbContext.ChangeTracker.Entries<Booking>()
            .FirstOrDefault(entry => entry.Entity.Id == bookingId);
        if (tracked is not null)
        {
            tracked.Property(booking => booking.PaymentStatus).CurrentValue = BookingPaymentStatus.Paid;
            tracked.Property(booking => booking.PaymentStatus).OriginalValue = BookingPaymentStatus.Paid;
            tracked.Property(booking => booking.PaidAtUtc).CurrentValue = nowUtc;
            tracked.Property(booking => booking.PaidAtUtc).OriginalValue = nowUtc;
            tracked.Property(booking => booking.UpdatedAtUtc).CurrentValue = nowUtc;
            tracked.Property(booking => booking.UpdatedAtUtc).OriginalValue = nowUtc;
        }

        return true;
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
        return _dbContext.SaveChangesAsync(cancellationToken);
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
