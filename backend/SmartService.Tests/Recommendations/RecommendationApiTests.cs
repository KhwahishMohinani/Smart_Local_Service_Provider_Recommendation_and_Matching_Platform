using System.Net;
using System.Net.Http.Json;
using SmartService.Application.Recommendations.Dtos;
using SmartService.Tests.Auth;
using SmartService.Tests.ServiceRequests;
using static SmartService.Tests.ServiceRequests.ServiceRequestApiClient;

namespace SmartService.Tests.Recommendations;

public sealed class RecommendationApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly ServiceRequestApiClient _api;

    public RecommendationApiTests(SmartServiceApiFactory factory)
    {
        _api = new ServiceRequestApiClient(factory.CreateClient());
    }

    [Fact]
    public async Task GetRecommendations_ReturnsVerifiedNearbyProvider_ForOpenRequest()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(service.Id));

        var response = await GetRecommendationsAsync(created.Id, Customer);
        var recommendations = await response.Content.ReadFromJsonAsync<RecommendedProviderResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(recommendations);
        var provider = Assert.Single(recommendations);
        Assert.Equal("CoolAir Services", provider.BusinessName);
        Assert.Equal(899m, provider.Price);
        Assert.Equal(6, provider.ExperienceYears);
        Assert.False(provider.HasRating);
        Assert.NotEmpty(provider.Reasons);
    }

    [Fact]
    public async Task GetRecommendations_ReturnsNoProviders_WhenNobodyOffersTheService()
    {
        var service = await _api.GetCatalogueServiceAsync("Tap Leakage");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(service.Id));

        var response = await GetRecommendationsAsync(created.Id, Customer);
        var recommendations = await response.Content.ReadFromJsonAsync<RecommendedProviderResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(recommendations);
        Assert.Empty(recommendations);
    }

    [Fact]
    public async Task GetRecommendations_ReturnsNotFound_ForAnotherCustomersRequest()
    {
        var otherCustomerEmail = await _api.RegisterOtherCustomerAsync();
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        var otherRequest = await _api.CreateRequestAsync(otherCustomerEmail, CreateValidRequest(service.Id));

        var response = await GetRecommendationsAsync(otherRequest.Id, Customer);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommendations_ReturnsBadRequest_ForCancelledRequest()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(service.Id));

        using var cancelRequest = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            $"/api/service-requests/{created.Id}/cancel",
            Customer);
        var cancelResponse = await _api.Http.SendAsync(cancelRequest);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var response = await GetRecommendationsAsync(created.Id, Customer);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommendations_RejectsAnonymousAndProviderCallers()
    {
        var anonymous = await _api.Http.GetAsync("/api/service-requests/1/recommendations");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var providerResponse = await GetRecommendationsAsync(1, Provider);
        Assert.Equal(HttpStatusCode.Forbidden, providerResponse.StatusCode);
    }

    private async Task<HttpResponseMessage> GetRecommendationsAsync(int requestId, string email)
    {
        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{requestId}/recommendations",
            email);
        return await _api.Http.SendAsync(request);
    }
}
