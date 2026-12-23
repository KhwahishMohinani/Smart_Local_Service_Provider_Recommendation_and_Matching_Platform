namespace SmartService.Application.Recommendations.Dtos;

public sealed record RecommendedProviderResponse(
    int ProviderId,
    string BusinessName,
    string Description,
    double DistanceKm,
    decimal ServiceRadiusKm,
    decimal AverageRating,
    bool HasRating,
    int ExperienceYears,
    decimal Price,
    int MatchScore,
    IReadOnlyList<string> Reasons);
