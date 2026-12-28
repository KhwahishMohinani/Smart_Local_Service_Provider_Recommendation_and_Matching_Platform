using System.Net;
using System.Net.Http.Json;
using SmartService.Application.AdminDirectory.Dtos;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Tests.Auth;
using SmartService.Tests.Bookings;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.AdminDirectory;

public sealed class AdminDirectoryApiTests : IClassFixture<SmartServiceApiFactory>
{
    private const string CustomersPath = "/api/admin/customers";
    private const string RequestsPath = "/api/admin/requests";
    private const string BookingsPath = "/api/admin/bookings";

    private readonly BookingApiClient _api;

    public AdminDirectoryApiTests(SmartServiceApiFactory factory)
    {
        _api = new BookingApiClient(factory);
    }

    [Theory]
    [InlineData(CustomersPath)]
    [InlineData(RequestsPath)]
    [InlineData(BookingsPath)]
    [InlineData(RequestsPath + "/1")]
    [InlineData(BookingsPath + "/1")]
    public async Task OnlyAdmins_CanOpenTheLists(string path)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Http.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.SendAsync(HttpMethod.Get, path, Customer)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.SendAsync(HttpMethod.Get, path, CoolAir)).StatusCode);
    }

    [Theory]
    [InlineData(CustomersPath + "?status=Blocked", "Customer status is not valid.")]
    [InlineData(RequestsPath + "?status=1", "Request status is not valid.")]
    [InlineData(BookingsPath + "?status=Unknown", "Booking status is not valid.")]
    [InlineData(CustomersPath + "?page=0", "Page is not valid.")]
    [InlineData(RequestsPath + "?page=2147483647", "Page is not valid.")]
    [InlineData(BookingsPath + "?pageSize=101", "Page size must be between 1 and 100.")]
    [InlineData(BookingsPath + "?paymentStatus=Refunded", "Payment status is not valid.")]
    [InlineData(CustomersPath + "?joinedFrom=27-12-2026", "Dates must use yyyy-MM-dd and fall between 2000 and 2100.")]
    [InlineData(RequestsPath + "?slotTo=9999-12-31", "Dates must use yyyy-MM-dd and fall between 2000 and 2100.")]
    [InlineData(BookingsPath + "?slotFrom=2026-12-28&slotTo=2026-12-27", "The start date must be on or before the end date.")]
    public async Task InvalidQueries_AreRejected(string path, string message)
    {
        var response = await _api.SendAsync(HttpMethod.Get, path, Admin);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, await ReadMessageAsync(response));
    }

    [Fact]
    public async Task Customers_ListsOnlyCustomerAccounts_WithTheirActivityCounts()
    {
        var customer = await _api.RegisterCustomerAsync();
        await BookAsync(customer, dayOffset: 20, hour: 10);

        var all = await GetAsync<AdminCustomerResponse>($"{CustomersPath}?pageSize=100");
        var found = await GetAsync<AdminCustomerResponse>($"{CustomersPath}?email={customer}");
        var inactive = await GetAsync<AdminCustomerResponse>($"{CustomersPath}?status=Inactive&email={customer}");

        Assert.Contains(all.Items, item => item.Email == Customer);
        Assert.DoesNotContain(all.Items, item => item.Email is Admin or CoolAir);
        var summary = Assert.Single(found.Items);
        Assert.Equal("Other Customer", summary.FullName);
        Assert.Equal("9876543210", summary.MobileNumber);
        Assert.True(summary.IsActive);
        Assert.Equal(1, summary.RequestCount);
        Assert.Equal(1, summary.BookingCount);
        Assert.Empty(inactive.Items);
    }

    [Fact]
    public async Task Requests_ShowTheCustomerAndMatchedProvider_AndFilterByStatus()
    {
        var customer = await _api.RegisterCustomerAsync();
        var customerId = await _api.GetUserIdAsync(customer);
        var booking = await BookAsync(customer, dayOffset: 21, hour: 10);
        var pending = await _api.CreateRequestAsync(customer, "AC Not Cooling", 21, 14);

        var all = await GetAsync<AdminServiceRequestResponse>($"{RequestsPath}?customerId={customerId}");
        var booked = await GetAsync<AdminServiceRequestResponse>($"{RequestsPath}?status=booked&customer={customer}");

        Assert.Equal(2, all.TotalCount);
        var matching = all.Items.Single(item => item.Id == pending.Id);
        Assert.Equal("Matching", matching.Status);
        Assert.Null(matching.ProviderBusinessName);

        var matched = Assert.Single(booked.Items);
        Assert.Equal(booking.ServiceRequestId, matched.Id);
        Assert.Equal("Other Customer", matched.CustomerName);
        Assert.Equal(booking.ProviderProfileId, matched.ProviderProfileId);
        Assert.Equal(booking.ProviderBusinessName, matched.ProviderBusinessName);
    }

    [Fact]
    public async Task BookedRequests_KeepTheBookingPrice_AfterTheCataloguePriceChanges()
    {
        var customer = await _api.RegisterCustomerAsync();
        var customerId = await _api.GetUserIdAsync(customer);
        var booking = await BookAsync(customer, dayOffset: 19, hour: 10);
        var pending = await _api.CreateRequestAsync(customer, booking.ServiceName, 19, 14);
        var catalogue = await _api.SendAsync(HttpMethod.Get, "/api/admin/catalogue/services", Admin);
        var service = (await catalogue.Content.ReadFromJsonAsync<CatalogueServiceResponse[]>(JsonOptions))!
            .Single(candidate => candidate.Id == pending.ServiceId);
        var newPrice = booking.Price + 100m;

        await UpdateCataloguePriceAsync(service, newPrice);
        try
        {
            var requests = await GetAsync<AdminServiceRequestResponse>($"{RequestsPath}?customerId={customerId}");

            Assert.Equal(booking.Price, requests.Items.Single(item => item.Id == booking.ServiceRequestId).CustomerPrice);
            Assert.Equal(newPrice, requests.Items.Single(item => item.Id == pending.Id).CustomerPrice);
        }
        finally
        {
            await UpdateCataloguePriceAsync(service, service.CustomerPrice);
        }
    }

    [Fact]
    public async Task Bookings_IncludeEveryStatus_AndNeverExposeTheStartCode()
    {
        var customer = await _api.RegisterCustomerAsync();
        var customerId = await _api.GetUserIdAsync(customer);
        var accepted = await BookAsync(customer, dayOffset: 22, hour: 10);
        var cancelled = await BookAsync(customer, dayOffset: 22, hour: 14);
        Assert.Equal(HttpStatusCode.OK, (await _api.CancelBookingAsync(customer, cancelled.Id)).StatusCode);
        _api.PinClock(22, hour: 9, minute: 50);
        await _api.ProcessDueWorkAsync();
        Assert.NotNull((await _api.GetStoredBookingAsync(accepted.Id)).StartOtp);

        var response = await _api.SendAsync(HttpMethod.Get, $"{BookingsPath}?customerId={customerId}", Admin);
        var body = await response.Content.ReadAsStringAsync();
        var page = (await response.Content.ReadFromJsonAsync<PagedResponse<AdminBookingResponse>>(JsonOptions))!;
        var onlyCancelled = await GetAsync<AdminBookingResponse>(
            $"{BookingsPath}?customerId={customerId}&status=Cancelled");

        Assert.DoesNotContain("otp", body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(new[] { cancelled.Id, accepted.Id }, page.Items.Select(item => item.Id));
        var summary = page.Items[1];
        Assert.Equal("Other Customer", summary.CustomerName);
        Assert.Equal(accepted.ProviderBusinessName, summary.ProviderBusinessName);
        Assert.Equal(accepted.Price, summary.Price);
        Assert.Null(summary.PaymentStatus);
        Assert.Equal(cancelled.Id, Assert.Single(onlyCancelled.Items).Id);
    }

    [Fact]
    public async Task Lists_AreSplitIntoPages()
    {
        var customer = await _api.RegisterCustomerAsync();
        var customerId = await _api.GetUserIdAsync(customer);
        var first = await BookAsync(customer, dayOffset: 23, hour: 10);
        var second = await BookAsync(customer, dayOffset: 23, hour: 14);

        var pageOne = await GetAsync<AdminBookingResponse>($"{BookingsPath}?customerId={customerId}&pageSize=1");
        var pageTwo = await GetAsync<AdminBookingResponse>(
            $"{BookingsPath}?customerId={customerId}&pageSize=1&page=2");
        var beyond = await GetAsync<AdminBookingResponse>(
            $"{BookingsPath}?customerId={customerId}&pageSize=1&page=3");

        Assert.Equal(2, pageOne.TotalCount);
        Assert.Equal(second.Id, Assert.Single(pageOne.Items).Id);
        Assert.Equal(2, pageTwo.Page);
        Assert.Equal(first.Id, Assert.Single(pageTwo.Items).Id);
        Assert.Empty(beyond.Items);
        Assert.Equal(2, beyond.TotalCount);
    }

    [Fact]
    public async Task Customers_CanBeFilteredByEachField()
    {
        var customer = await _api.RegisterCustomerAsync();
        var summary = Assert.Single((await GetAsync<AdminCustomerResponse>($"{CustomersPath}?email={customer}")).Items);
        var joinedOn = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(summary.JoinedAtUtc, SmartServiceApiFactory.PlatformTimeZone));
        var day = joinedOn.ToString("yyyy-MM-dd");
        var nextDay = joinedOn.AddDays(1).ToString("yyyy-MM-dd");

        var matching = await GetAsync<AdminCustomerResponse>(
            $"{CustomersPath}?email={customer}&name=other&mobile=98765&joinedFrom={day}&joinedTo={day}&status=Active");
        var nameIsNotEmail = await GetAsync<AdminCustomerResponse>($"{CustomersPath}?name={customer}");
        var otherMobile = await GetAsync<AdminCustomerResponse>($"{CustomersPath}?email={customer}&mobile=11111");
        var laterJoin = await GetAsync<AdminCustomerResponse>($"{CustomersPath}?email={customer}&joinedFrom={nextDay}");

        Assert.Equal(summary.Id, Assert.Single(matching.Items).Id);
        Assert.Empty(nameIsNotEmail.Items);
        Assert.Empty(otherMobile.Items);
        Assert.Empty(laterJoin.Items);
    }

    [Fact]
    public async Task Requests_CanBeFilteredByEachField()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 24, hour: 10);
        var pending = await _api.CreateRequestAsync(customer, "AC Gas Refilling", 25, 10);
        var path = $"{RequestsPath}?customer={customer}";
        var provider = Uri.EscapeDataString(booking.ProviderBusinessName);

        var matching = await GetAsync<AdminServiceRequestResponse>(
            $"{path}&service=cooling&provider={provider}&address=ratanada"
            + $"&slotFrom={Day(24)}&slotTo={Day(24)}&status=Booked");
        var later = await GetAsync<AdminServiceRequestResponse>($"{path}&slotFrom={Day(25)}");
        var category = await GetAsync<AdminServiceRequestResponse>(
            $"{path}&service={Uri.EscapeDataString(booking.CategoryName)}");
        var otherAddress = await GetAsync<AdminServiceRequestResponse>($"{path}&address=Paota");
        var providerOnly = await GetAsync<AdminServiceRequestResponse>($"{path}&provider={provider}");

        Assert.Equal(booking.ServiceRequestId, Assert.Single(matching.Items).Id);
        Assert.Equal(pending.Id, Assert.Single(later.Items).Id);
        Assert.Equal(2, category.TotalCount);
        Assert.Empty(otherAddress.Items);
        Assert.Equal(booking.ServiceRequestId, Assert.Single(providerOnly.Items).Id);
    }

    [Fact]
    public async Task Requests_MatchTheProviderOnlyWhenTheListShowsThem()
    {
        var customer = await _api.RegisterCustomerAsync();
        var missed = await BookAsync(customer, dayOffset: 26, hour: 10);
        var dropped = await BookAsync(customer, dayOffset: 26, hour: 14);
        Assert.Equal(HttpStatusCode.OK, (await _api.UpdateBookingStatusAsync(CoolAir, dropped.Id, "Cancelled")).StatusCode);
        _api.PinClock(26, hour: 18, minute: 0);
        await _api.ProcessDueWorkAsync();

        var found = await GetAsync<AdminServiceRequestResponse>(
            $"{RequestsPath}?customer={customer}&status=Expired&provider={Uri.EscapeDataString(missed.ProviderBusinessName)}");

        Assert.Equal(missed.ServiceRequestId, Assert.Single(found.Items).Id);
    }

    [Fact]
    public async Task Bookings_CanBeFilteredByEachField()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 27, hour: 10);
        var path = $"{BookingsPath}?customer={customer}";

        var matching = await GetAsync<AdminBookingResponse>(
            $"{path}&service=cooling&provider={Uri.EscapeDataString(booking.ProviderBusinessName)}"
            + $"&address=ratanada&slotFrom={Day(27)}&slotTo={Day(27)}");
        var earlier = await GetAsync<AdminBookingResponse>($"{path}&slotTo={Day(26)}");
        var otherProvider = await GetAsync<AdminBookingResponse>($"{path}&provider=nobody");
        var notCompleted = await GetAsync<AdminBookingResponse>($"{path}&paymentStatus=Unpaid");

        _api.PinClock(27, hour: 9, minute: 45);
        var startCode = (await _api.GetCustomerBookingsAsync(customer)).Single().StartOtp!;
        Assert.Equal(HttpStatusCode.OK, (await _api.StartBookingAsync(CoolAir, booking.Id, startCode)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed")).StatusCode);
        var unpaid = await GetAsync<AdminBookingResponse>($"{path}&paymentStatus=Unpaid");
        Assert.Equal(HttpStatusCode.OK, (await _api.MarkAdminBookingPaidAsync(booking.Id)).StatusCode);
        var paid = await GetAsync<AdminBookingResponse>($"{path}&paymentStatus=paid");
        var stillUnpaid = await GetAsync<AdminBookingResponse>($"{path}&paymentStatus=Unpaid");

        Assert.Equal(booking.Id, Assert.Single(matching.Items).Id);
        Assert.Empty(earlier.Items);
        Assert.Empty(otherProvider.Items);
        Assert.Empty(notCompleted.Items);
        Assert.Equal(booking.Id, Assert.Single(unpaid.Items).Id);
        Assert.Equal(booking.Id, Assert.Single(paid.Items).Id);
        Assert.Empty(stillUnpaid.Items);
    }

    [Fact]
    public async Task FieldFilters_RejectOverlongText()
    {
        var response = await _api.SendAsync(HttpMethod.Get, $"{BookingsPath}?provider={new string('a', 101)}", Admin);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Search must be 100 characters or fewer.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task RequestDetails_ListEveryBookingAndMarkTheMatchedOne()
    {
        var customer = await _api.RegisterCustomerAsync();
        var dropped = await BookAsync(customer, dayOffset: 28, hour: 10);
        Assert.Equal(HttpStatusCode.OK, (await _api.UpdateBookingStatusAsync(CoolAir, dropped.Id, "Cancelled")).StatusCode);
        var current = await BookAsync(customer, dayOffset: 28, hour: 14);

        var rematched = await GetItemAsync<AdminServiceRequestDetailResponse>($"{RequestsPath}/{dropped.ServiceRequestId}");
        var booked = await GetItemAsync<AdminServiceRequestDetailResponse>($"{RequestsPath}/{current.ServiceRequestId}");

        Assert.Null(rematched.MatchedBookingId);
        Assert.Equal(dropped.Id, Assert.Single(rematched.Bookings).Id);
        Assert.Equal("Other Customer", booked.Request.CustomerName);
        Assert.Equal(current.Id, booked.MatchedBookingId);
        var linked = Assert.Single(booked.Bookings);
        Assert.Equal(current.ProviderBusinessName, linked.ProviderBusinessName);
        Assert.Equal("Accepted", linked.Status);
    }

    [Fact]
    public async Task BookingDetails_IncludeHistory_AndNeverExposeTheStartCode()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 29, hour: 10);
        _api.PinClock(29, hour: 9, minute: 50);
        await _api.ProcessDueWorkAsync();
        Assert.NotNull((await _api.GetStoredBookingAsync(booking.Id)).StartOtp);

        var details = await GetItemAsync<BookingResponse>($"{BookingsPath}/{booking.Id}");

        Assert.Equal(booking.Id, details.Id);
        Assert.Equal(booking.Description, details.Description);
        Assert.Equal("Other Customer", details.CustomerName);
        Assert.NotEmpty(details.History);
        Assert.Null(details.StartOtp);
        Assert.False(details.CanRate);
    }

    [Theory]
    [InlineData(RequestsPath + "/999999")]
    [InlineData(BookingsPath + "/999999")]
    public async Task MissingDetails_ReturnNotFound(string path)
    {
        var response = await _api.SendAsync(HttpMethod.Get, path, Admin);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static string Day(int dayOffset) => PlatformDate(dayOffset).ToString("yyyy-MM-dd");

    private async Task<PagedResponse<T>> GetAsync<T>(string path)
    {
        var response = await _api.SendAsync(HttpMethod.Get, path, Admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PagedResponse<T>>(JsonOptions))!;
    }

    private async Task<T> GetItemAsync<T>(string path)
    {
        var response = await _api.SendAsync(HttpMethod.Get, path, Admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;
    }

    private async Task UpdateCataloguePriceAsync(CatalogueServiceResponse service, decimal price)
    {
        var response = await _api.SendAsync(
            HttpMethod.Put,
            $"/api/admin/catalogue/services/{service.Id}",
            Admin,
            new UpdateCatalogueServiceRequest(service.CategoryId, service.Name, service.Description, price));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<BookingResponse> BookAsync(string customerEmail, int dayOffset, int hour)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(customerEmail, "AC Not Cooling", dayOffset, hour);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        return await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
    }
}
