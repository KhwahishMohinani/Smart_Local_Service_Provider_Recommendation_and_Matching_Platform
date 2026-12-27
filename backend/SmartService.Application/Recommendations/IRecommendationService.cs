using SmartService.Application.Recommendations.Dtos;
using SmartService.Domain.Entities;

namespace SmartService.Application.Recommendations;

public interface IRecommendationService
{
    /// <summary>
    /// Ranks verified providers who offer the requested service within their radius.
    /// The request must be loaded with its service.
    /// </summary>
    Task<IReadOnlyList<RecommendedProviderResponse>> RankAsync(
        ServiceRequest serviceRequest,
        CancellationToken cancellationToken);
}
