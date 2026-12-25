using SmartService.Application.Common.Exceptions;
using SmartService.Application.Recommendations;
using SmartService.Application.ServiceRequests;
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

    private readonly FakeServiceRequestStore _requestStore = new();
    private readonly FakeRecommendationStore _recommendationStore = new();
    private readonly RecommendationService _service;

    public RecommendationServiceTests()
    {
        _service = new RecommendationService(_requestStore, _recommendationStore);
        _requestStore.Add(CreateRequest(1));
    }

    [Fact]
    public async Task GetRecommendationsAsync_ExcludesProvidersOutsideTheirServiceRadius()
    {
        _recommendationStore.Add(CreateProvider(1, "Nearby Fix", latitude: 26.2489m, radiusKm: 15));
        _recommendationStore.Add(CreateProvider(2, "Too Far Fix", latitude: 26.9124m, longitude: 75.7873m, radiusKm: 15));

        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal("Nearby Fix", recommended.BusinessName);
    }

    [Fact]
    public async Task GetRecommendationsAsync_ExcludesProviders_WhoDoNotOfferTheServiceActively()
    {
        _recommendationStore.Add(CreateProvider(1, "Offers It"));
        _recommendationStore.Add(CreateProvider(2, "Offers Something Else", offeredServiceId: 99));
        _recommendationStore.Add(CreateProvider(3, "Paused Service", offeredServiceIsActive: false));

        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal("Offers It", recommended.BusinessName);
    }

    [Fact]
    public async Task GetRecommendationsAsync_RanksCloserProviderFirst_WhenOtherSignalsMatch()
    {
        _recommendationStore.Add(CreateProvider(1, "Farther", latitude: 26.2989m, radiusKm: 15));
        _recommendationStore.Add(CreateProvider(2, "Closer", latitude: 26.2409m, radiusKm: 15));

        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        Assert.Equal(["Closer", "Farther"], result.Select(provider => provider.BusinessName).ToArray());
        Assert.True(result[0].MatchScore > result[1].MatchScore);
    }

    [Fact]
    public async Task GetRecommendationsAsync_UsesRatingAndExperience_ToBreakEqualDistance()
    {
        _recommendationStore.Add(CreateProvider(1, "Average", rating: 3m, experienceYears: 2));
        _recommendationStore.Add(CreateProvider(2, "Top Rated", rating: 4.8m, experienceYears: 9));

        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        Assert.Equal("Top Rated", result[0].BusinessName);
        Assert.Equal(9, result[0].ExperienceYears);
    }

    [Fact]
    public async Task GetRecommendationsAsync_DoesNotBuryUnratedProviders()
    {
        _recommendationStore.Add(CreateProvider(1, "Unrated", rating: 0m, experienceYears: 5));
        _recommendationStore.Add(CreateProvider(2, "Poorly Rated", rating: 1.5m, experienceYears: 5));

        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        Assert.Equal("Unrated", result[0].BusinessName);
        Assert.False(result[0].HasRating);
        Assert.Contains("New provider, no ratings yet", result[0].Reasons);
    }

    [Fact]
    public async Task GetRecommendationsAsync_ReturnsPublishedPriceAndReasons()
    {
        _recommendationStore.Add(CreateProvider(1, "Reasoned", rating: 4.5m, experienceYears: 6, price: 899m));

        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        var recommended = Assert.Single(result);
        Assert.Equal(899m, recommended.Price);
        Assert.Contains("Less than 1 km from you", recommended.Reasons);
        Assert.Contains("Rated 4.5 out of 5", recommended.Reasons);
        Assert.Contains("6 years of experience in this category", recommended.Reasons);
    }

    [Fact]
    public async Task GetRecommendationsAsync_ReturnsCurrentCataloguePrice_NotThePriceCopiedWhenTheProviderJoined()
    {
        _requestStore.Add(CreateRequest(2, customerPrice: 999m));
        _recommendationStore.Add(CreateProvider(1, "Stale Price", price: 899m));

        var result = await _service.GetRecommendationsAsync(CustomerId, 2, CancellationToken.None);

        Assert.Equal(999m, Assert.Single(result).Price);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task GetRecommendationsAsync_Throws_WhenServiceOrCategoryWasRemoved(
        bool serviceIsActive,
        bool categoryIsActive)
    {
        _requestStore.Add(CreateRequest(2, serviceIsActive: serviceIsActive, categoryIsActive: categoryIsActive));
        _recommendationStore.Add(CreateProvider(1, "Still Listed"));

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.GetRecommendationsAsync(CustomerId, 2, CancellationToken.None));

        Assert.Equal("The selected service is not available.", exception.Message);
    }

    [Fact]
    public async Task GetRecommendationsAsync_ReturnsEmpty_WhenNoProviderQualifies()
    {
        var result = await _service.GetRecommendationsAsync(CustomerId, 1, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRecommendationsAsync_Throws_WhenRequestBelongsToAnotherCustomer()
    {
        await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            _service.GetRecommendationsAsync("someone-else", 1, CancellationToken.None));
    }

    [Fact]
    public async Task GetRecommendationsAsync_Throws_WhenRequestIsNotOpen()
    {
        _requestStore.Add(CreateRequest(2, ServiceRequestStatus.Cancelled));

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.GetRecommendationsAsync(CustomerId, 2, CancellationToken.None));

        Assert.Equal("Recommendations are only available for open requests.", exception.Message);
    }

    [Fact]
    public async Task GetRecommendationsAsync_Throws_WhenCustomerIsNotIdentified()
    {
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            _service.GetRecommendationsAsync(string.Empty, 1, CancellationToken.None));
    }

    private static ServiceRequest CreateRequest(
        int id,
        ServiceRequestStatus status = ServiceRequestStatus.Open,
        decimal customerPrice = 899m,
        bool serviceIsActive = true,
        bool categoryIsActive = true)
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
                Category = new ServiceCategory { Id = CategoryId, Name = "AC Repair", IsActive = categoryIsActive },
                Name = "AC Gas Refilling",
                CustomerPrice = customerPrice,
                IsActive = serviceIsActive
            },
            Latitude = CustomerLatitude,
            Longitude = CustomerLongitude,
            Status = status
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

    private sealed class FakeServiceRequestStore : IServiceRequestStore
    {
        private readonly List<ServiceRequest> _requests = [];

        public void Add(ServiceRequest request) => _requests.Add(request);

        public Task<IReadOnlyList<ServiceRequest>> ListByCustomerAsync(
            string customerUserId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<ServiceRequest>>(
                _requests.Where(request => request.CustomerUserId == customerUserId).ToArray());
        }

        public Task<ServiceRequest?> FindByIdForCustomerAsync(
            int requestId,
            string customerUserId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_requests.FirstOrDefault(
                request => request.Id == requestId && request.CustomerUserId == customerUserId));
        }

        public Task AddAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
        {
            _requests.Add(serviceRequest);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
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
