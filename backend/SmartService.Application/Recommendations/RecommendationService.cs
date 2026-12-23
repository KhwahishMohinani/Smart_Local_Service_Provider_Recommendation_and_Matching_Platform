using SmartService.Application.Common.Exceptions;
using SmartService.Application.Recommendations.Dtos;
using SmartService.Application.ServiceRequests;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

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
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            throw new ForbiddenAccessException("The current customer could not be identified.");
        }

        var serviceRequest = await _serviceRequestStore.FindByIdForCustomerAsync(
                requestId,
                customerUserId,
                cancellationToken)
            ?? throw new ResourceNotFoundException("The service request was not found.");

        if (serviceRequest.Status != ServiceRequestStatus.Open)
        {
            throw new RequestValidationException("Recommendations are only available for open requests.");
        }

        var candidates = await _recommendationStore.ListCandidateProvidersAsync(
            serviceRequest.ServiceId,
            cancellationToken);

        // Completed bookings do not exist yet, so repeat hires cannot be counted. The weights
        // without the repeat signal are used until the booking phase provides that data.
        var weights = RecommendationWeights.WithoutRepeatHires;

        return candidates
            .Select(provider => BuildRecommendation(provider, serviceRequest, weights))
            .OfType<ScoredProvider>()
            .OrderByDescending(scored => scored.Score)
            .ThenBy(scored => scored.Response.DistanceKm)
            .ThenBy(scored => scored.Response.BusinessName, StringComparer.OrdinalIgnoreCase)
            .Select(scored => scored.Response)
            .ToArray();
    }

    private static ScoredProvider? BuildRecommendation(
        ProviderProfile provider,
        ServiceRequest serviceRequest,
        RecommendationWeights weights)
    {
        var offeredService = provider.OfferedServices.FirstOrDefault(
            offered => offered.ServiceId == serviceRequest.ServiceId && offered.IsActive);
        if (offeredService is null)
        {
            return null;
        }

        var distanceKm = GeoDistance.BetweenKm(
            serviceRequest.Latitude,
            serviceRequest.Longitude,
            provider.Latitude,
            provider.Longitude);
        if (distanceKm > (double)provider.ServiceRadiusKm)
        {
            return null;
        }

        var categoryId = serviceRequest.Service.CategoryId;
        var experienceYears = provider.CategoryExperiences
            .Where(experience => experience.CategoryId == categoryId)
            .Select(experience => experience.ExperienceYears)
            .DefaultIfEmpty(0)
            .Max();

        var signals = new RecommendationSignals(
            distanceKm,
            provider.ServiceRadiusKm,
            provider.AverageRating,
            experienceYears,
            RepeatHireCount: 0);
        var score = RecommendationScoreCalculator.Score(signals, weights);
        var roundedDistance = Math.Round(distanceKm, 1);
        var hasRating = provider.AverageRating > 0;

        var response = new RecommendedProviderResponse(
            provider.Id,
            provider.BusinessName,
            provider.Description,
            roundedDistance,
            provider.ServiceRadiusKm,
            hasRating ? Math.Round(provider.AverageRating, 1) : 0,
            hasRating,
            experienceYears,
            offeredService.IndicativePrice,
            (int)Math.Round(score * 100),
            BuildReasons(roundedDistance, hasRating, provider.AverageRating, experienceYears));

        return new ScoredProvider(score, response);
    }

    private static IReadOnlyList<string> BuildReasons(
        double distanceKm,
        bool hasRating,
        decimal averageRating,
        int experienceYears)
    {
        var reasons = new List<string>
        {
            distanceKm < 1 ? "Less than 1 km from you" : $"Within {distanceKm:0.#} km of you"
        };

        if (hasRating)
        {
            reasons.Add($"Rated {Math.Round(averageRating, 1):0.0} out of 5");
        }
        else
        {
            reasons.Add("New provider, no ratings yet");
        }

        if (experienceYears > 0)
        {
            reasons.Add(experienceYears == 1
                ? "1 year of experience in this category"
                : $"{experienceYears} years of experience in this category");
        }

        return reasons;
    }

    private sealed record ScoredProvider(double Score, RecommendedProviderResponse Response);
}
