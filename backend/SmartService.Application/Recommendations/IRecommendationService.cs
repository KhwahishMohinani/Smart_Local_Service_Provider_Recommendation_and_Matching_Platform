using SmartService.Application.Recommendations.Dtos;

namespace SmartService.Application.Recommendations;

public interface IRecommendationService
{
    Task<IReadOnlyList<RecommendedProviderResponse>> GetRecommendationsAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken);
}
