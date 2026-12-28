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

    Task<ProviderProfileResponse> AddOwnServicesAsync(
        string userId,
        AddProviderServicesRequest request,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> RemoveOwnServiceAsync(
        string userId,
        int offeredServiceId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> RemoveOwnPendingServiceAsync(
        string userId,
        int serviceId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> UpdateOwnExperienceAsync(
        string userId,
        int categoryId,
        UpdateProviderExperienceRequest request,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> DiscardOwnRevisionAsync(
        string userId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Records a provider name change for review. Returns true when the name was held back
    /// in a revision and must not be applied to the account yet.
    /// </summary>
    Task<bool> StageOrApplyFullNameChangeAsync(
        string userId,
        string currentFullName,
        string nextFullName,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> AcceptOwnRateCardAsync(
        string userId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> SubmitOwnProfileForVerificationAsync(
        string userId,
        CancellationToken cancellationToken);
}
