using SmartService.Domain.Entities;

namespace SmartService.Application.Availability;

public interface IProviderAvailabilityChecker
{
    /// <summary>
    /// The provider must be loaded with working hours and time off.
    /// </summary>
    Task<bool> IsFreeAsync(ProviderProfile provider, DateTime slotStart, CancellationToken cancellationToken);
}
