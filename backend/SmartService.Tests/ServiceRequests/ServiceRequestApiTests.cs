using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Identity;
using SmartService.Tests.Auth;

namespace SmartService.Tests.ServiceRequests;

public sealed class ServiceRequestApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ServiceRequestApiTests(SmartServiceApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateOwnRequest_StartsMatching_ForCustomer()
    {
        var service = await GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await CreateCustomerRequestAsync("customer@company.com", CreateValidRequest(service.Id));

        Assert.Equal(service.Id, created.ServiceId);
        Assert.Equal("AC Gas Refilling", created.ServiceName);
        Assert.Equal("AC Repair", created.CategoryName);
        Assert.Equal("Matching", created.Status);
        Assert.Null(created.MatchedProvider);
        Assert.Equal("AC is running but not cooling.", created.Description);
        Assert.Equal(1000m, created.Budget);
        Assert.Equal(899m, created.CustomerPrice);
    }

    [Fact]
    public async Task CreateOwnRequest_MarksNoProviderFound_WhenNobodyOffersTheService()
    {
        var service = await GetCatalogueServiceAsync("Tap Leakage");
        var created = await CreateCustomerRequestAsync("customer@company.com", CreateValidRequest(service.Id));

        Assert.Equal("NoProviderFound", created.Status);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenPreferredTimeIsNotOnTheHour()
    {
        var service = await GetCatalogueServiceAsync("AC Gas Refilling");
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            "customer@company.com");
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "AC is running but not cooling.",
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 30),
            null));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("on the hour", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenSlotIsInsideTheMinimumLeadTime()
    {
        var service = await GetCatalogueServiceAsync("AC Gas Refilling");
        var platformNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, SmartServiceApiFactory.PlatformTimeZone);
        var nextWholeHour = new DateTime(
                platformNow.Year,
                platformNow.Month,
                platformNow.Day,
                platformNow.Hour,
                0,
                0)
            .AddHours(2);

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            "customer@company.com");
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "AC is running but not cooling.",
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(nextWholeHour),
            TimeOnly.FromDateTime(nextWholeHour),
            null));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("2 hours 15 minutes", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetOwnRequests_ReturnsOnlyTheSignedInCustomersRequests()
    {
        var otherCustomerEmail = $"customer-{Guid.NewGuid():N}@example.com";
        await RegisterCustomerAsync(otherCustomerEmail);

        var service = await GetCatalogueServiceAsync("Tap Leakage");
        var ownRequest = await CreateCustomerRequestAsync(
            "customer@company.com",
            CreateValidRequest(service.Id, "Kitchen tap is leaking."));
        await CreateCustomerRequestAsync(
            otherCustomerEmail,
            CreateValidRequest(service.Id, "Bathroom tap is leaking."));

        using var listRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "/api/service-requests",
            "customer@company.com");
        var listResponse = await _client.SendAsync(listRequest);
        var requests = await listResponse.Content.ReadFromJsonAsync<ServiceRequestResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.NotNull(requests);
        Assert.Contains(requests, request => request.Id == ownRequest.Id);
        Assert.DoesNotContain(requests, request => request.Description == "Bathroom tap is leaking.");
    }

    [Fact]
    public async Task GetOwnRequest_ReturnsNotFound_ForAnotherCustomersRequest()
    {
        var otherCustomerEmail = $"customer-{Guid.NewGuid():N}@example.com";
        await RegisterCustomerAsync(otherCustomerEmail);

        var service = await GetCatalogueServiceAsync("Switch Repair");
        var otherRequest = await CreateCustomerRequestAsync(
            otherCustomerEmail,
            CreateValidRequest(service.Id, "Bedroom switch is sparking."));

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{otherRequest.Id}",
            "customer@company.com");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnRequest_ChangesRequest_AndRestartsMatching()
    {
        var originalService = await GetCatalogueServiceAsync("AC Not Cooling");
        var updatedService = await GetCatalogueServiceAsync("AC Installation");
        var created = await CreateCustomerRequestAsync(
            "customer@company.com",
            CreateValidRequest(originalService.Id));

        using var updateRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"/api/service-requests/{created.Id}",
            "customer@company.com");
        updateRequest.Content = JsonContent.Create(new SaveServiceRequestRequest(
            updatedService.Id,
            "Need a new split AC installed.",
            "Sardarpura, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            new TimeOnly(11, 0),
            1600m));
        var updateResponse = await _client.SendAsync(updateRequest);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(updatedService.Id, updated.ServiceId);
        Assert.Equal("Need a new split AC installed.", updated.Description);
        Assert.Equal("Sardarpura, Jodhpur", updated.Address);
        Assert.Equal(1600m, updated.Budget);
        Assert.Equal("Matching", updated.Status);
    }

    [Fact]
    public async Task CancelOwnRequest_MarksRequestCancelled_AndBlocksFurtherEdits()
    {
        var service = await GetCatalogueServiceAsync("Home Deep Cleaning");
        var created = await CreateCustomerRequestAsync(
            "customer@company.com",
            CreateValidRequest(service.Id, "Need a full home clean."));

        using var cancelRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            $"/api/service-requests/{created.Id}/cancel",
            "customer@company.com");
        var cancelResponse = await _client.SendAsync(cancelRequest);
        var cancelled = await cancelResponse.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);

        using var updateRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"/api/service-requests/{created.Id}",
            "customer@company.com");
        updateRequest.Content = JsonContent.Create(CreateValidRequest(service.Id, "Updated after cancel."));
        var updateResponse = await _client.SendAsync(updateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsForbidden_ForProvider()
    {
        var service = await GetCatalogueServiceAsync("Fan Installation");
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            "provider@company.com");
        request.Content = JsonContent.Create(CreateValidRequest(service.Id));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenPreferredDateIsInThePast()
    {
        var service = await GetCatalogueServiceAsync("Pipe Blockage");
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            "customer@company.com");
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "Kitchen sink is blocked.",
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            new TimeOnly(10, 0),
            400m));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenBudgetIsNotPositive()
    {
        var service = await GetCatalogueServiceAsync("Sofa Cleaning");
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            "customer@company.com");
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "Sofa needs cleaning.",
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 0),
            0m));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<ServiceRequestResponse> CreateCustomerRequestAsync(
        string email,
        SaveServiceRequestRequest body)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/service-requests", email);
        request.Content = JsonContent.Create(body);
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
            "customer@company.com");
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
            new RegisterRequest("Other Customer", email, "9876543210", "P@55word12345", UserRoleNames.Customer));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string path, string email)
    {
        var token = await LoginAsync(email);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "P@55word12345"));
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);
        return payload.Token;
    }

    private static SaveServiceRequestRequest CreateValidRequest(
        int serviceId,
        string description = "AC is running but not cooling.")
    {
        return new SaveServiceRequestRequest(
            serviceId,
            description,
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 0),
            1000m);
    }
}
