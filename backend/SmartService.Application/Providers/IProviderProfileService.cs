using SmartService.Application.Providers.Dtos;

namespace SmartService.Application.Providers;

public interface IProviderProfileService
{
    Task<ProviderProfileResponse> GetOwnProfileAsync(string userId, CancellationToken cancellationToken);

    Task<ProviderProfileResponse> UpdateOwnProfileAsync(
        string userId,
        UpdateProviderProfileRequest request,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> UpdateOwnIdentityAsync(
        string userId,
        UpdateProviderIdentityRequest request,
        CancellationToken cancellationToken);

    Task<IdentityDocumentFile> GetOwnIdentityDocumentAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> AddOwnServiceAsync(
        string userId,
        AddProviderServiceRequest request,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> AddOwnServicesAsync(
        string userId,
        AddProviderServicesRequest request,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> RemoveOwnServiceAsync(
        string userId,
        int offeredServiceId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> AcceptOwnRateCardAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> SubmitOwnProfileForVerificationAsync(
        string userId,
        CancellationToken cancellationToken);
}
