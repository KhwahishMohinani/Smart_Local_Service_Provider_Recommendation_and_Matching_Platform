using SmartService.Domain.Entities;

namespace SmartService.Application.Recommendations;

public interface IRecommendationStore
{
    /// <summary>
    /// Verified, active, available providers that actively offer the service.
    /// Includes category experience and offered services. Distance is not filtered here.
    /// </summary>
    Task<IReadOnlyList<ProviderProfile>> ListCandidateProvidersAsync(
        int serviceId,
        CancellationToken cancellationToken);
}
