using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Application.Recommendations.Dtos;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Identity;
using SmartService.Tests.Auth;

namespace SmartService.Tests.Recommendations;

public sealed class RecommendationApiTests : IClassFixture<SmartServiceApiFactory>
{
    private const string CustomerEmail = "customer@company.com";
    private const string Password = "P@55word12345";

    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public RecommendationApiTests(SmartServiceApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetRecommendations_ReturnsVerifiedNearbyProvider_ForOpenRequest()
    {
        var service = await GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await CreateRequestAsync(CustomerEmail, service.Id);

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{created.Id}/recommendations",
            CustomerEmail);
        var response = await _client.SendAsync(request);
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
        var service = await GetCatalogueServiceAsync("Tap Leakage");
        var created = await CreateRequestAsync(CustomerEmail, service.Id);

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{created.Id}/recommendations",
            CustomerEmail);
        var response = await _client.SendAsync(request);
        var recommendations = await response.Content.ReadFromJsonAsync<RecommendedProviderResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(recommendations);
        Assert.Empty(recommendations);
    }

    [Fact]
    public async Task GetRecommendations_ReturnsNotFound_ForAnotherCustomersRequest()
    {
        var otherCustomerEmail = $"customer-{Guid.NewGuid():N}@example.com";
        await RegisterCustomerAsync(otherCustomerEmail);
        var service = await GetCatalogueServiceAsync("AC Gas Refilling");
        var otherRequest = await CreateRequestAsync(otherCustomerEmail, service.Id);

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{otherRequest.Id}/recommendations",
            CustomerEmail);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommendations_ReturnsBadRequest_ForCancelledRequest()
    {
        var service = await GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await CreateRequestAsync(CustomerEmail, service.Id);

        using var cancelRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            $"/api/service-requests/{created.Id}/cancel",
            CustomerEmail);
        var cancelResponse = await _client.SendAsync(cancelRequest);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{created.Id}/recommendations",
            CustomerEmail);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommendations_RejectsAnonymousAndProviderCallers()
    {
        var anonymous = await _client.GetAsync("/api/service-requests/1/recommendations");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var providerRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "/api/service-requests/1/recommendations",
            "provider@company.com");
        var providerResponse = await _client.SendAsync(providerRequest);
        Assert.Equal(HttpStatusCode.Forbidden, providerResponse.StatusCode);
    }

    private async Task<ServiceRequestResponse> CreateRequestAsync(string email, int serviceId)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/service-requests", email);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            serviceId,
            "Need someone to take a look.",
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 0),
            1000m));
        var response = await _client.SendAsync(request);
        var created = await response.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(created);
        return created;
    }

    private async Task<CatalogueServiceResponse> GetCatalogueServiceAsync(string serviceName)
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "/api/catalogue/services",
            CustomerEmail);
        var response = await _client.SendAsync(request);
        var services = await response.Content.ReadFromJsonAsync<CatalogueServiceResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(services);
        return services.Single(service => service.Name == serviceName);
    }

    private async Task RegisterCustomerAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Other Customer", email, "9876543210", Password, UserRoleNames.Customer));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string path, string email)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);

        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", payload.Token);
        return request;
    }
}
