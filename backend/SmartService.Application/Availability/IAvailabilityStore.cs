using SmartService.Domain.Entities;

namespace SmartService.Application.Availability;

public interface IAvailabilityStore
{
    Task<ProviderProfile?> FindProfileWithAvailabilityAsync(string userId, CancellationToken cancellationToken);

    void RemoveWorkingHours(IEnumerable<ProviderWorkingHours> workingHours);

    void RemoveTimeOff(ProviderTimeOff timeOff);

    Task<bool> HasActiveBookingAsync(int providerProfileId, DateTime slotStart, CancellationToken cancellationToken);

    Task<IReadOnlyList<DateTime>> FindActiveBookingSlotsAsync(
        int providerProfileId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
