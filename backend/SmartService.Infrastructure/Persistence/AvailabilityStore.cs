using Microsoft.EntityFrameworkCore;
using SmartService.Application.Availability;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class AvailabilityStore : IAvailabilityStore
{
    private readonly ApplicationDbContext _dbContext;

    public AvailabilityStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ProviderProfile?> FindProfileWithAvailabilityAsync(string userId, CancellationToken cancellationToken)
    {
        return _dbContext.ProviderProfiles
            .Include(profile => profile.WorkingHours)
            .Include(profile => profile.TimeOff)
            .FirstOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);
    }

    public void RemoveWorkingHours(IEnumerable<ProviderWorkingHours> workingHours)
    {
        _dbContext.ProviderWorkingHours.RemoveRange(workingHours);
    }

    public void RemoveTimeOff(ProviderTimeOff timeOff)
    {
        _dbContext.ProviderTimeOff.Remove(timeOff);
    }

    public Task<bool> HasActiveBookingAsync(
        int providerProfileId,
        DateTime slotStart,
        CancellationToken cancellationToken)
    {
        return _dbContext.Bookings.AnyAsync(
            booking => booking.ProviderProfileId == providerProfileId
                && booking.SlotStart == slotStart
                && (booking.Status == BookingStatus.Accepted || booking.Status == BookingStatus.InProgress),
            cancellationToken);
    }

    public async Task<IReadOnlyList<DateTime>> FindActiveBookingSlotsAsync(
        int providerProfileId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Bookings
            .AsNoTracking()
            .Where(booking => booking.ProviderProfileId == providerProfileId
                && booking.SlotStart < to
                && from < booking.SlotEnd
                && (booking.Status == BookingStatus.Accepted || booking.Status == BookingStatus.InProgress))
            .OrderBy(booking => booking.SlotStart)
            .Select(booking => booking.SlotStart)
            .ToListAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
