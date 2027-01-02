using SmartService.Application.Recommendations;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Tests.Recommendations;

public sealed class RecommendationServiceTests
{
    private const string CustomerId = "customer-1";
    private const int ServiceId = 10;
    private const int CategoryId = 1;

    // Customer sits in central Jodhpur.
    private const decimal CustomerLatitude = 26.2389m;
    private const decimal CustomerLongitude = 73.0243m;

    private readonly FakeRecommendationStore _recommendationStore = new();
    private readonly RecommendationService _service;
    private readonly ServiceRequest _request = CreateRequest(1);

    public RecommendationServiceTests()
    {
        _service = new RecommendationService(_recommendationStore);
    }

    [Fact]
    public async Task RankAsync_ExcludesProvidersWithCityLevelCoordinates()
    {
        _recommendationStore.Add(CreateProvider(1, "Nearby Fix"));
        var coarse = CreateProvider(2, "City Pin Fix");
        coarse.GeocodePrecision = "city";
        _recommendationStore.Add(coarse);

        var result = await _service.RankAsync(_request, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal("Nearby Fix", recommended.BusinessName);
    }

    [Fact]
    public async Task RankAsync_ExcludesProvidersOutsideTheirServiceRadius()
    {
        _recommendationStore.Add(CreateProvider(1, "Nearby Fix", latitude: 26.2489m, radiusKm: 15));
        _recommendationStore.Add(CreateProvider(2, "Too Far Fix", latitude: 26.9124m, longitude: 75.7873m, radiusKm: 15));

        var result = await _service.RankAsync(_request, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal("Nearby Fix", recommended.BusinessName);
    }

    [Fact]
    public async Task RankAsync_ExcludesProviders_WhoDoNotOfferTheServiceActively()
    {
        _recommendationStore.Add(CreateProvider(1, "Offers It"));
        _recommendationStore.Add(CreateProvider(2, "Offers Something Else", offeredServiceId: 99));
        _recommendationStore.Add(CreateProvider(3, "Paused Service", offeredServiceIsActive: false));

        var result = await _service.RankAsync(_request, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal("Offers It", recommended.BusinessName);
    }

    [Fact]
    public async Task RankAsync_RanksCloserProviderFirst_WhenOtherSignalsMatch()
    {
        _recommendationStore.Add(CreateProvider(1, "Farther", latitude: 26.2989m, radiusKm: 15));
        _recommendationStore.Add(CreateProvider(2, "Closer", latitude: 26.2409m, radiusKm: 15));

        var result = await _service.RankAsync(_request, CancellationToken.None);

        Assert.Equal(["Closer", "Farther"], result.Select(provider => provider.BusinessName).ToArray());
        Assert.True(result[0].MatchScore > result[1].MatchScore);
    }

    [Fact]
    public async Task RankAsync_UsesRatingAndExperience_ToBreakEqualDistance()
    {
        _recommendationStore.Add(CreateProvider(1, "Average", rating: 3m, experienceYears: 2));
        _recommendationStore.Add(CreateProvider(2, "Top Rated", rating: 4.8m, experienceYears: 9));

        var result = await _service.RankAsync(_request, CancellationToken.None);

        Assert.Equal("Top Rated", result[0].BusinessName);
        Assert.Equal(9, result[0].ExperienceYears);
    }

    [Fact]
    public async Task RankAsync_DoesNotBuryUnratedProviders()
    {
        _recommendationStore.Add(CreateProvider(1, "Unrated", rating: 0m, experienceYears: 5));
        _recommendationStore.Add(CreateProvider(2, "Poorly Rated", rating: 1.5m, experienceYears: 5));

        var result = await _service.RankAsync(_request, CancellationToken.None);

        Assert.Equal("Unrated", result[0].BusinessName);
        Assert.False(result[0].HasRating);
        Assert.Contains("New provider, no ratings yet", result[0].Reasons);
    }

    [Fact]
    public async Task RankAsync_ReturnsPublishedPriceAndReasons()
    {
        _recommendationStore.Add(CreateProvider(1, "Reasoned", rating: 4.5m, experienceYears: 6, price: 899m));

        var result = await _service.RankAsync(_request, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal(899m, recommended.Price);
        Assert.Contains("Less than 1 km from you", recommended.Reasons);
        Assert.Contains("Rated 4.5 out of 5", recommended.Reasons);
        Assert.Contains("6 years of experience in this category", recommended.Reasons);
    }

    [Fact]
    public async Task RankAsync_ReturnsCurrentCataloguePrice_NotThePriceCopiedWhenTheProviderJoined()
    {
        var request = CreateRequest(2, customerPrice: 999m);
        _recommendationStore.Add(CreateProvider(1, "Stale Price", price: 899m));

        var result = await _service.RankAsync(request, CancellationToken.None);

        Assert.Equal(999m, Assert.Single(result).Price);
    }

    [Fact]
    public async Task RankAsync_ReturnsEmpty_WhenNoProviderQualifies()
    {
        var result = await _service.RankAsync(_request, CancellationToken.None);

        Assert.Empty(result);
    }

    private static ServiceRequest CreateRequest(int id, decimal customerPrice = 899m)
    {
        return new ServiceRequest
        {
            Id = id,
            CustomerUserId = CustomerId,
            ServiceId = ServiceId,
            Service = new Service
            {
                Id = ServiceId,
                CategoryId = CategoryId,
                Category = new ServiceCategory { Id = CategoryId, Name = "AC Repair", IsActive = true },
                Name = "AC Gas Refilling",
                CustomerPrice = customerPrice,
                IsActive = true
            },
            Latitude = CustomerLatitude,
            Longitude = CustomerLongitude,
            Status = ServiceRequestStatus.Matching
        };
    }

    private static ProviderProfile CreateProvider(
        int id,
        string businessName,
        decimal latitude = CustomerLatitude,
        decimal longitude = CustomerLongitude,
        decimal radiusKm = 15,
        decimal rating = 0,
        int experienceYears = 3,
        decimal price = 899m,
        int offeredServiceId = ServiceId,
        bool offeredServiceIsActive = true)
    {
        return new ProviderProfile
        {
            Id = id,
            BusinessName = businessName,
            Description = $"{businessName} description",
            Latitude = latitude,
            Longitude = longitude,
            GeocodePrecision = "suburb",
            ServiceRadiusKm = radiusKm,
            AverageRating = rating,
            VerificationStatus = VerificationStatus.Verified,
            CategoryExperiences =
            [
                new ProviderCategory { ProviderId = id, CategoryId = CategoryId, ExperienceYears = experienceYears }
            ],
            OfferedServices =
            [
                new ProviderService
                {
                    ProviderId = id,
                    ServiceId = offeredServiceId,
                    IndicativePrice = price,
                    IsActive = offeredServiceIsActive
                }
            ]
        };
    }

    private sealed class FakeRecommendationStore : IRecommendationStore
    {
        private readonly List<ProviderProfile> _providers = [];

        public void Add(ProviderProfile provider) => _providers.Add(provider);

        public Task<IReadOnlyList<ProviderProfile>> ListCandidateProvidersAsync(
            int serviceId,
            CancellationToken cancellationToken)
        {
            // The real store pre-filters on service; the service re-checks, so return everything here.
            return Task.FromResult<IReadOnlyList<ProviderProfile>>(_providers.ToArray());
        }
    }
}
