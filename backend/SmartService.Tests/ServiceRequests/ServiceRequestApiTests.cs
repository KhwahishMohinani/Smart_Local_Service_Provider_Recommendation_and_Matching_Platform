using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartService.Application.Catalogue;
using SmartService.Application.Providers;
using SmartService.Application.ServiceRequests;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Tests.Auth;
using static SmartService.Tests.ServiceRequests.ServiceRequestApiClient;

namespace SmartService.Tests.ServiceRequests;

public sealed class ServiceRequestApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly SmartServiceApiFactory _factory;
    private readonly ServiceRequestApiClient _api;

    public ServiceRequestApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new ServiceRequestApiClient(factory.CreateClient());
    }

    [Fact]
    public async Task CreateOwnRequest_SavesOpenRequest_ForCustomer()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(service.Id));

        Assert.Equal(service.Id, created.ServiceId);
        Assert.Equal("AC Gas Refilling", created.ServiceName);
        Assert.Equal("AC Repair", created.CategoryName);
        Assert.Equal("Open", created.Status);
        Assert.Equal("AC is running but not cooling.", created.Description);
        Assert.Equal(899m, created.CustomerPrice);
    }

    [Fact]
    public async Task GetOwnRequests_ReturnsOnlyTheSignedInCustomersRequests()
    {
        var otherCustomerEmail = await _api.RegisterOtherCustomerAsync();

        var service = await _api.GetCatalogueServiceAsync("Tap Leakage");
        var ownRequest = await _api.CreateRequestAsync(
            Customer,
            CreateValidRequest(service.Id, "Kitchen tap is leaking."));
        await _api.CreateRequestAsync(
            otherCustomerEmail,
            CreateValidRequest(service.Id, "Bathroom tap is leaking."));

        using var listRequest = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "/api/service-requests",
            Customer);
        var listResponse = await _api.Http.SendAsync(listRequest);
        var requests = await listResponse.Content.ReadFromJsonAsync<ServiceRequestResponse[]>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.NotNull(requests);
        Assert.Contains(requests, request => request.Id == ownRequest.Id);
        Assert.DoesNotContain(requests, request => request.Description == "Bathroom tap is leaking.");
    }

    [Fact]
    public async Task GetOwnRequest_ReturnsNotFound_ForAnotherCustomersRequest()
    {
        var otherCustomerEmail = await _api.RegisterOtherCustomerAsync();

        var service = await _api.GetCatalogueServiceAsync("Switch Repair");
        var otherRequest = await _api.CreateRequestAsync(
            otherCustomerEmail,
            CreateValidRequest(service.Id, "Bedroom switch is sparking."));

        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/service-requests/{otherRequest.Id}",
            Customer);
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnRequest_ChangesOpenRequest()
    {
        var originalService = await _api.GetCatalogueServiceAsync("AC Not Cooling");
        var updatedService = await _api.GetCatalogueServiceAsync("AC Installation");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(originalService.Id));

        using var updateRequest = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"/api/service-requests/{created.Id}",
            Customer);
        updateRequest.Content = JsonContent.Create(new SaveServiceRequestRequest(
            updatedService.Id,
            "Need a new split AC installed.",
            "Sardarpura, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            new TimeOnly(11, 30)));
        var updateResponse = await _api.Http.SendAsync(updateRequest);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(updatedService.Id, updated.ServiceId);
        Assert.Equal("Need a new split AC installed.", updated.Description);
        Assert.Equal("Sardarpura, Jodhpur", updated.Address);
        Assert.Equal("Open", updated.Status);
    }

    [Fact]
    public async Task CancelOwnRequest_MarksRequestCancelled_AndBlocksFurtherEdits()
    {
        var service = await _api.GetCatalogueServiceAsync("Home Deep Cleaning");
        var created = await _api.CreateRequestAsync(
            Customer,
            CreateValidRequest(service.Id, "Need a full home clean."));

        using var cancelRequest = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            $"/api/service-requests/{created.Id}/cancel",
            Customer);
        var cancelResponse = await _api.Http.SendAsync(cancelRequest);
        var cancelled = await cancelResponse.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);

        using var updateRequest = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"/api/service-requests/{created.Id}",
            Customer);
        updateRequest.Content = JsonContent.Create(CreateValidRequest(service.Id, "Updated after cancel."));
        var updateResponse = await _api.Http.SendAsync(updateRequest);

        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsForbidden_ForProvider()
    {
        var service = await _api.GetCatalogueServiceAsync("Fan Installation");
        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Provider);
        request.Content = JsonContent.Create(CreateValidRequest(service.Id));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenPreferredDateIsInThePast()
    {
        var service = await _api.GetCatalogueServiceAsync("Pipe Blockage");
        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Customer);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "Kitchen sink is blocked.",
            "Ratanada, Jodhpur",
            DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            new TimeOnly(10, 0)));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0, 30, HttpStatusCode.BadRequest)]
    [InlineData(2, 0, HttpStatusCode.OK)]
    public async Task CreateOwnRequest_ChecksPreferredSlotInIndianTime(
        int preferredHour,
        int preferredMinute,
        HttpStatusCode expectedStatus)
    {
        // 20:00 UTC on 10 Jan is 01:30 IST on 11 Jan, so 00:30 IST that day has already passed.
        var clock = new FixedTimeProvider(new DateTimeOffset(2027, 1, 10, 20, 0, 0, TimeSpan.Zero));
        using var client = CreateClientWithServiceRequestClock(clock);
        var service = await _api.GetCatalogueServiceAsync("Fan Installation");

        var token = await _api.LoginAsync(Customer);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/service-requests");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "Ceiling fan is making noise.",
            "Ratanada, Jodhpur",
            new DateOnly(2027, 1, 11),
            new TimeOnly(preferredHour, preferredMinute)));
        var response = await client.SendAsync(request);

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    private HttpClient CreateClientWithServiceRequestClock(TimeProvider clock)
    {
        return _factory
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IServiceRequestService>();
                services.AddScoped<IServiceRequestService>(provider => new ServiceRequestService(
                    provider.GetRequiredService<IServiceRequestStore>(),
                    provider.GetRequiredService<ICatalogueStore>(),
                    provider.GetRequiredService<IGeocodingService>(),
                    clock));
            }))
            .CreateClient();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
