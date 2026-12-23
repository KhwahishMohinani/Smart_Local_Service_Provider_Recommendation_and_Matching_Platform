using SmartService.Application.Recommendations;

namespace SmartService.Tests.Recommendations;

public sealed class RecommendationScoreCalculatorTests
{
    [Fact]
    public void WeightsWithoutRepeatHires_SumToOne()
    {
        var weights = RecommendationWeights.WithoutRepeatHires;

        Assert.Equal(1.0, weights.Distance + weights.Rating + weights.Experience + weights.RepeatHire, 6);
        Assert.Equal(0, weights.RepeatHire);
    }

    [Fact]
    public void WeightsWithRepeatHires_SumToOne()
    {
        var weights = RecommendationWeights.WithRepeatHires;

        Assert.Equal(1.0, weights.Distance + weights.Rating + weights.Experience + weights.RepeatHire, 6);
    }

    [Theory]
    [InlineData(0, 10, 1.0)]
    [InlineData(5, 10, 0.5)]
    [InlineData(10, 10, 0.0)]
    [InlineData(25, 10, 0.0)]
    [InlineData(3, 0, 0.0)]
    public void DistanceScore_FallsAsProviderGetsFartherWithinTheirRadius(
        double distanceKm,
        double radiusKm,
        double expected)
    {
        Assert.Equal(expected, RecommendationScoreCalculator.DistanceScore(distanceKm, (decimal)radiusKm), 6);
    }

    [Fact]
    public void RatingScore_IsNeutral_WhenProviderHasNoRatingYet()
    {
        Assert.Equal(RecommendationScoreCalculator.NeutralRatingScore, RecommendationScoreCalculator.RatingScore(0m));
    }

    [Theory]
    [InlineData(5.0, 1.0)]
    [InlineData(2.5, 0.5)]
    [InlineData(9.0, 1.0)]
    public void RatingScore_ScalesToFiveStars(double rating, double expected)
    {
        Assert.Equal(expected, RecommendationScoreCalculator.RatingScore((decimal)rating), 6);
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(5, 0.5)]
    [InlineData(10, 1.0)]
    [InlineData(30, 1.0)]
    public void ExperienceScore_IsCappedAtTenYears(int years, double expected)
    {
        Assert.Equal(expected, RecommendationScoreCalculator.ExperienceScore(years), 6);
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(1, 1.0 / 3)]
    [InlineData(3, 1.0)]
    [InlineData(10, 1.0)]
    public void RepeatHireScore_IsCappedAtThreeHires(int hires, double expected)
    {
        Assert.Equal(expected, RecommendationScoreCalculator.RepeatHireScore(hires), 6);
    }

    [Fact]
    public void Score_RanksNearbyExperiencedProviderAboveDistantNewcomer()
    {
        var weights = RecommendationWeights.WithoutRepeatHires;
        var nearby = new RecommendationSignals(1, 15, 4.5m, 8, 0);
        var distant = new RecommendationSignals(14, 15, 0m, 1, 0);

        Assert.True(
            RecommendationScoreCalculator.Score(nearby, weights)
            > RecommendationScoreCalculator.Score(distant, weights));
    }

    [Fact]
    public void Score_ReordersProviders_WhenRepeatHiresAreWeighted()
    {
        var weights = RecommendationWeights.WithRepeatHires;
        var slightlyCloser = new RecommendationSignals(4, 15, 4m, 5, 0);
        var previouslyHired = new RecommendationSignals(5, 15, 4m, 5, 3);

        Assert.True(
            RecommendationScoreCalculator.Score(previouslyHired, weights)
            > RecommendationScoreCalculator.Score(slightlyCloser, weights));
    }

    [Fact]
    public void GeoDistance_MatchesKnownDistance()
    {
        // Jodhpur (26.2389, 73.0243) to Jaipur (26.9124, 75.7873) is roughly 290 km.
        var distance = GeoDistance.BetweenKm(26.2389m, 73.0243m, 26.9124m, 75.7873m);

        Assert.InRange(distance, 280, 300);
        Assert.Equal(0, GeoDistance.BetweenKm(26.2389m, 73.0243m, 26.2389m, 73.0243m), 6);
    }
}
