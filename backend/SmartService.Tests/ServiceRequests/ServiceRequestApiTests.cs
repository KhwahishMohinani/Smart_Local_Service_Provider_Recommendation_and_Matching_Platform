using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Tests.Addresses;
using SmartService.Tests.Auth;
using static SmartService.Tests.ServiceRequests.ServiceRequestApiClient;

namespace SmartService.Tests.ServiceRequests;

public sealed class ServiceRequestApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly ServiceRequestApiClient _api;

    public ServiceRequestApiTests(SmartServiceApiFactory factory)
    {
        _api = new ServiceRequestApiClient(factory.CreateClient());
    }

    [Fact]
    public async Task CreateOwnRequest_StartsMatching_ForCustomer()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(service.Id));

        Assert.Equal(service.Id, created.ServiceId);
        Assert.Equal("AC Gas Refilling", created.ServiceName);
        Assert.Equal("AC Repair", created.CategoryName);
        Assert.Equal("Matching", created.Status);
        Assert.Null(created.MatchedProvider);
        Assert.Equal("AC is running but not cooling.", created.Description);
        Assert.Equal(TestAddresses.RatanadaDisplay, created.Address);
        Assert.Equal("India", created.PostalAddress.Country);
        Assert.Equal(899m, created.CustomerPrice);
    }

    [Fact]
    public async Task CreateOwnRequest_MarksNoProviderFound_WhenNobodyOffersTheService()
    {
        var service = await _api.GetCatalogueServiceAsync("Tap Leakage");
        var created = await _api.CreateRequestAsync(Customer, CreateValidRequest(service.Id));

        Assert.Equal("NoProviderFound", created.Status);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenPreferredTimeIsNotOnTheHour()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Customer);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "AC is running but not cooling.",
            TestAddresses.Ratanada,
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 30)));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("on the hour", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenSlotIsInsideTheMinimumLeadTime()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        var platformNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, SmartServiceApiFactory.PlatformTimeZone);
        var nextWholeHour = new DateTime(
                platformNow.Year,
                platformNow.Month,
                platformNow.Day,
                platformNow.Hour,
                0,
                0)
            .AddHours(2);

        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Customer);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "AC is running but not cooling.",
            TestAddresses.Ratanada,
            DateOnly.FromDateTime(nextWholeHour),
            TimeOnly.FromDateTime(nextWholeHour)));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("2 hours 15 minutes", await response.Content.ReadAsStringAsync());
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
    public async Task UpdateOwnRequest_ChangesRequest_AndRestartsMatching()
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
            TestAddresses.Sardarpura,
            DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            new TimeOnly(11, 0)));
        var updateResponse = await _api.Http.SendAsync(updateRequest);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal(updatedService.Id, updated.ServiceId);
        Assert.Equal("Need a new split AC installed.", updated.Description);
        Assert.Equal(TestAddresses.SardarpuraDisplay, updated.Address);
        Assert.Equal("Sardarpura", updated.PostalAddress.Area);
        Assert.Equal("Jodhpur", updated.PostalAddress.City);
        Assert.Equal("Rajasthan", updated.PostalAddress.State);
        Assert.Equal("Matching", updated.Status);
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
            TestAddresses.Ratanada,
            DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            new TimeOnly(10, 0)));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenPinCodeIsInvalid()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Customer);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "AC is running but not cooling.",
            TestAddresses.Create("Ratanada", "12 Test House", pinCode: "12345"),
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 0)));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("PIN code", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateOwnRequest_ReturnsBadRequest_WhenStateIsUnknown()
    {
        var service = await _api.GetCatalogueServiceAsync("AC Gas Refilling");
        using var request = await _api.CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Customer);
        request.Content = JsonContent.Create(new SaveServiceRequestRequest(
            service.Id,
            "AC is running but not cooling.",
            TestAddresses.Ratanada with { State = "Atlantis" },
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            new TimeOnly(10, 0)));
        var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Indian state", await response.Content.ReadAsStringAsync());
    }
}
