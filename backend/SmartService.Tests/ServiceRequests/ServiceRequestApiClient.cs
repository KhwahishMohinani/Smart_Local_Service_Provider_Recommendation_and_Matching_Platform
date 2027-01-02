using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Identity;
using SmartService.Tests.Addresses;

namespace SmartService.Tests.ServiceRequests;

/// <summary>
/// Shared HTTP helpers for the service request API tests.
/// </summary>
public sealed class ServiceRequestApiClient
{
    public const string Customer = "customer@company.com";
    public const string Provider = "provider@company.com";
    public const string Password = "P@55word12345";

    public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ServiceRequestApiClient(HttpClient http)
    {
        Http = http;
    }

    public HttpClient Http { get; }

    public static SaveServiceRequestRequest CreateValidRequest(
        int serviceId,
        string description = "AC is running but not cooling.")
    {
        return new SaveServiceRequestRequest(
            serviceId,
            description,
            TestAddresses.Ratanada,
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 0));
    }

    public async Task<ServiceRequestResponse> CreateRequestAsync(string email, SaveServiceRequestRequest body)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/service-requests", email);
        request.Content = JsonContent.Create(body);
        var response = await Http.SendAsync(request);
        var created = await response.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(created);
        return created;
    }

    public async Task<CatalogueServiceResponse> GetCatalogueServiceAsync(string serviceName)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/catalogue/services", Customer);
        var response = await Http.SendAsync(request);
        var services = await response.Content.ReadFromJsonAsync<CatalogueServiceResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(services);
        return services.Single(service => service.Name == serviceName);
    }

    public async Task<string> RegisterOtherCustomerAsync()
    {
        var email = $"customer-{Guid.NewGuid():N}@example.com";
        var response = await Http.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Other Customer", email, "9876543210", Password, UserRoleNames.Customer));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return email;
    }

    public async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string path, string email)
    {
        var token = await LoginAsync(email);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    public async Task<string> LoginAsync(string email)
    {
        var response = await Http.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        Assert.NotNull(payload);
        return payload.Token;
    }
}
