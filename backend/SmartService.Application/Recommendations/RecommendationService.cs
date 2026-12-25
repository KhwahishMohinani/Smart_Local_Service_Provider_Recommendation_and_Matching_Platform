using SmartService.Application.Recommendations.Dtos;
using SmartService.Application.ServiceRequests;
using SmartService.Domain.Entities;

namespace SmartService.Application.Recommendations;

public sealed class RecommendationService : IRecommendationService
{
    private readonly IServiceRequestStore _serviceRequestStore;
    private readonly IRecommendationStore _recommendationStore;

    public RecommendationService(
        IServiceRequestStore serviceRequestStore,
        IRecommendationStore recommendationStore)
    {
        _serviceRequestStore = serviceRequestStore;
        _recommendationStore = recommendationStore;
    }

    public async Task<IReadOnlyList<RecommendedProviderResponse>> GetRecommendationsAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        var serviceRequest = await _serviceRequestStore.GetRequiredOwnRequestAsync(
            customerUserId,
            requestId,
            cancellationToken);
        ServiceRequestGuard.EnsureRequestIsOpen(
            serviceRequest,
            "Recommendations are only available for open requests.");
        ServiceRequestGuard.EnsureServiceIsAvailable(serviceRequest.Service);

        var candidates = await _recommendationStore.ListCandidateProvidersAsync(
            serviceRequest.ServiceId,
            cancellationToken);
        var weights = RecommendationWeights.Default;
        var price = serviceRequest.Service.CustomerPrice;

        return candidates
            .Where(provider => OffersServiceActively(provider, serviceRequest.ServiceId))
            .Select(provider => (Provider: provider, Signals: BuildSignals(provider, serviceRequest)))
            .Where(candidate => IsWithinServiceRadius(candidate.Signals))
            .Select(candidate => new RankedProvider(
                candidate.Provider,
                candidate.Signals,
                RecommendationScoreCalculator.Score(candidate.Signals, weights)))
            .OrderByDescending(ranked => ranked.Score)
            .ThenBy(ranked => ranked.Signals.DistanceKm)
            .ThenBy(ranked => ranked.Provider.BusinessName, StringComparer.OrdinalIgnoreCase)
            .Select(ranked => ToResponse(ranked, price))
            .ToArray();
    }

    private static bool OffersServiceActively(ProviderProfile provider, int serviceId)
    {
        return provider.OfferedServices.Any(offered => offered.ServiceId == serviceId && offered.IsActive);
    }

    private static bool IsWithinServiceRadius(RecommendationSignals signals)
    {
        return signals.DistanceKm <= (double)signals.ServiceRadiusKm;
    }

    private static RecommendationSignals BuildSignals(ProviderProfile provider, ServiceRequest serviceRequest)
    {
        var distanceKm = GeoDistance.BetweenKm(
            serviceRequest.Latitude,
            serviceRequest.Longitude,
            provider.Latitude,
            provider.Longitude);

        var categoryId = serviceRequest.Service.CategoryId;
        var experienceYears = provider.CategoryExperiences
            .Where(experience => experience.CategoryId == categoryId)
            .Select(experience => experience.ExperienceYears)
            .DefaultIfEmpty(0)
            .Max();

        return new RecommendationSignals(
            distanceKm,
            provider.ServiceRadiusKm,
            provider.AverageRating,
            experienceYears);
    }

    private static RecommendedProviderResponse ToResponse(RankedProvider ranked, decimal price)
    {
        var provider = ranked.Provider;
        var signals = ranked.Signals;
        var roundedDistance = Math.Round(signals.DistanceKm, 1);
        var hasRating = RecommendationScoreCalculator.HasRating(signals.AverageRating);
        var roundedRating = hasRating ? Math.Round(signals.AverageRating, 1) : 0;

        return new RecommendedProviderResponse(
            provider.Id,
            provider.BusinessName,
            provider.Description,
            roundedDistance,
            provider.ServiceRadiusKm,
            roundedRating,
            hasRating,
            signals.ExperienceYears,
            price,
            (int)Math.Round(ranked.Score * 100),
            BuildReasons(roundedDistance, hasRating, roundedRating, signals.ExperienceYears));
    }

    private static IReadOnlyList<string> BuildReasons(
        double roundedDistanceKm,
        bool hasRating,
        decimal roundedRating,
        int experienceYears)
    {
        var reasons = new List<string>
        {
            roundedDistanceKm < 1 ? "Less than 1 km from you" : $"Within {roundedDistanceKm:0.#} km of you"
        };

        reasons.Add(hasRating ? $"Rated {roundedRating:0.0} out of 5" : "New provider, no ratings yet");

        if (experienceYears > 0)
        {
            reasons.Add(experienceYears == 1
                ? "1 year of experience in this category"
                : $"{experienceYears} years of experience in this category");
        }

        return reasons;
    }

    private sealed record RankedProvider(ProviderProfile Provider, RecommendationSignals Signals, double Score);
}
