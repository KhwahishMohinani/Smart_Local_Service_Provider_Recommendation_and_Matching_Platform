using SmartService.Application.Availability.Dtos;

namespace SmartService.Application.Availability;

public interface IProviderAvailabilityService
{
    Task<ProviderAvailabilityResponse> GetOwnAvailabilityAsync(string userId, CancellationToken cancellationToken);

    Task<ProviderAvailabilityResponse> SaveOwnWorkingHoursAsync(
        string userId,
        SaveWorkingHoursRequest request,
        CancellationToken cancellationToken);

    Task<ProviderAvailabilityResponse> AddOwnTimeOffAsync(
        string userId,
        AddTimeOffRequest request,
        CancellationToken cancellationToken);

    Task<ProviderAvailabilityResponse> RemoveOwnTimeOffAsync(
        string userId,
        int timeOffId,
        CancellationToken cancellationToken);
}
