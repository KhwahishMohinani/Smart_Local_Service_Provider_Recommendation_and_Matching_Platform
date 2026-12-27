using SmartService.Application.Providers.Dtos;

namespace SmartService.Application.Providers;

public interface IProviderVerificationService
{
    Task<IReadOnlyList<AdminProviderSummaryResponse>> ListProvidersAsync(
        string? verificationStatus,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> GetProviderAsync(int providerId, CancellationToken cancellationToken);

    Task<IdentityDocumentFile> GetProviderIdentityDocumentAsync(
        int providerId,
        CancellationToken cancellationToken);

    Task<ProviderProfileResponse> UpdateVerificationAsync(
        int providerId,
        UpdateProviderVerificationRequest request,
        CancellationToken cancellationToken);
}
