namespace SmartService.Application.Recommendations;

public sealed record RecommendationSignals(
    double DistanceKm,
    decimal ServiceRadiusKm,
    decimal AverageRating,
    int ExperienceYears);

public sealed record RecommendationWeights(
    double Distance,
    double Rating,
    double Experience)
{
    public static RecommendationWeights Default { get; } = new(0.50, 0.3125, 0.1875);
}

/// <summary>
/// Turns provider signals into a 0-1 score. Every signal is normalised to 0-1 first, then weighted.
/// Price is deliberately not a signal: it is the admin-set catalogue price for every provider.
/// </summary>
public static class RecommendationScoreCalculator
{
    public const double NeutralRatingScore = 0.5;
    public const decimal MaxRating = 5m;
    public const int ExperienceCapYears = 10;

    public static double Score(RecommendationSignals signals, RecommendationWeights weights)
    {
        return weights.Distance * DistanceScore(signals.DistanceKm, signals.ServiceRadiusKm)
            + weights.Rating * RatingScore(signals.AverageRating)
            + weights.Experience * ExperienceScore(signals.ExperienceYears);
    }

    /// <summary>1 when the provider is at the customer's door, 0 at the edge of the provider's radius.</summary>
    public static double DistanceScore(double distanceKm, decimal serviceRadiusKm)
    {
        var radius = (double)serviceRadiusKm;
        if (radius <= 0)
        {
            return 0;
        }

        return Math.Clamp(1 - distanceKm / radius, 0, 1);
    }

    /// <summary>A provider starts at 0 and only gets an average once a customer has rated them.</summary>
    public static bool HasRating(decimal averageRating)
    {
        return averageRating > 0;
    }

    /// <summary>Providers with no rating yet get a neutral score so new providers are not buried.</summary>
    public static double RatingScore(decimal averageRating)
    {
        if (!HasRating(averageRating))
        {
            return NeutralRatingScore;
        }

        return Math.Clamp((double)(averageRating / MaxRating), 0, 1);
    }

    public static double ExperienceScore(int experienceYears)
    {
        return Math.Clamp((double)experienceYears / ExperienceCapYears, 0, 1);
    }
}
