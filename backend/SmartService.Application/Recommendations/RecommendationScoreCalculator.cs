namespace SmartService.Application.Recommendations;

public sealed record RecommendationSignals(
    double DistanceKm,
    decimal ServiceRadiusKm,
    decimal AverageRating,
    int ExperienceYears,
    int RepeatHireCount);

public sealed record RecommendationWeights(
    double Distance,
    double Rating,
    double Experience,
    double RepeatHire)
{
    /// <summary>Weights once completed bookings exist and repeat hires can be counted.</summary>
    public static RecommendationWeights WithRepeatHires { get; } = new(0.40, 0.25, 0.15, 0.20);

    /// <summary>Same weights with the repeat-hire share spread proportionally over the other signals.</summary>
    public static RecommendationWeights WithoutRepeatHires { get; } = new(
        0.40 / 0.80,
        0.25 / 0.80,
        0.15 / 0.80,
        0);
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
    public const int RepeatHireCap = 3;

    public static double Score(RecommendationSignals signals, RecommendationWeights weights)
    {
        return weights.Distance * DistanceScore(signals.DistanceKm, signals.ServiceRadiusKm)
            + weights.Rating * RatingScore(signals.AverageRating)
            + weights.Experience * ExperienceScore(signals.ExperienceYears)
            + weights.RepeatHire * RepeatHireScore(signals.RepeatHireCount);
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

    /// <summary>Providers with no rating yet get a neutral score so new providers are not buried.</summary>
    public static double RatingScore(decimal averageRating)
    {
        if (averageRating <= 0)
        {
            return NeutralRatingScore;
        }

        return Math.Clamp((double)(averageRating / MaxRating), 0, 1);
    }

    public static double ExperienceScore(int experienceYears)
    {
        return Math.Clamp((double)experienceYears / ExperienceCapYears, 0, 1);
    }

    /// <summary>Capped so repeat history boosts a provider without taking over the ranking.</summary>
    public static double RepeatHireScore(int repeatHireCount)
    {
        return Math.Clamp((double)repeatHireCount / RepeatHireCap, 0, 1);
    }
}
