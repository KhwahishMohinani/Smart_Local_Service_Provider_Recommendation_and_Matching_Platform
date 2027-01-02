using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Dashboard.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Infrastructure.Persistence;
using SmartService.Tests.Addresses;
using SmartService.Tests.Auth;
using SmartService.Tests.Bookings;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Dashboard;

public sealed class AdminDashboardApiTests : IClassFixture<SmartServiceApiFactory>
{
    private const string DashboardPath = "/api/admin/dashboard";

    private readonly SmartServiceApiFactory _factory;
    private readonly BookingApiClient _api;

    public AdminDashboardApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new BookingApiClient(factory);
    }

    [Theory]
    [InlineData(Customer)]
    [InlineData(CoolAir)]
    public async Task NonAdmins_CannotOpenTheDashboard(string email)
    {
        var response = await _api.SendAsync(HttpMethod.Get, DashboardPath, email);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUsers_CannotOpenTheDashboard()
    {
        var response = await _api.Http.GetAsync(DashboardPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnInvalidMonth_IsRejected()
    {
        var response = await _api.SendAsync(HttpMethod.Get, $"{DashboardPath}?month=soon", Admin);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Month must be in yyyy-MM format.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task Dashboard_CountsNewCustomersAndPendingProviders()
    {
        var month = ToMonth(PlatformDate(0));
        var before = await GetDashboardAsync(month);

        var customer = await _api.RegisterCustomerAsync();
        var providerId = await AddPendingProviderAsync(await _api.GetUserIdAsync(customer));
        var after = await GetDashboardAsync(month);

        Assert.Equal(before.TotalCustomers + 1, after.TotalCustomers);
        Assert.Equal(before.NewCustomersInMonth + 1, after.NewCustomersInMonth);
        Assert.Equal(before.TotalProviders + 1, after.TotalProviders);
        Assert.Equal(before.VerifiedProviders, after.VerifiedProviders);
        Assert.Equal(before.PendingVerifications + 1, after.PendingVerifications);
        Assert.Contains(after.PendingProviders, provider => provider.Id == providerId);
    }

    [Fact]
    public async Task Dashboard_ReportsCompletedAndUnpaidJobs_AndIgnoresCancelledBookings()
    {
        const int dayOffset = 60;
        var day = PlatformDate(dayOffset);
        var month = ToMonth(day);
        var customer = await _api.RegisterCustomerAsync();
        var before = await GetDashboardAsync(month);

        var completed = await BookAsync(customer, dayOffset, hour: 12);
        var cancelled = await BookAsync(customer, dayOffset, hour: 14);
        Assert.Equal(HttpStatusCode.OK, (await _api.CancelBookingAsync(customer, cancelled.Id)).StatusCode);
        await CompleteAsync(customer, completed, dayOffset);

        var after = await GetDashboardAsync(month);
        var activity = after.DailyActivity.Single(item => item.Date == day);

        Assert.Equal(before.TotalBookings + 1, after.TotalBookings);
        Assert.Equal(before.UnpaidJobs + 1, after.UnpaidJobs);
        Assert.Equal(1, activity.BookingCount);
        Assert.Equal(completed.Price, activity.BookingValue);
        Assert.Equal(before.BookingValue + completed.Price, after.BookingValue);
        Assert.Equal(before.CommissionAmount + completed.Price * 0.2m, after.CommissionAmount);
        Assert.Contains(after.TopServices, service => service.ServiceName == completed.ServiceName);

        await _api.MarkBookingPaidAsync(CoolAir, completed.Id);
    }

    private async Task<AdminDashboardResponse> GetDashboardAsync(string month)
    {
        var response = await _api.SendAsync(HttpMethod.Get, $"{DashboardPath}?month={month}", Admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AdminDashboardResponse>(JsonOptions))!;
    }

    private async Task<int> AddPendingProviderAsync(string userId)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var profile = new ProviderProfile
        {
            UserId = userId,
            BusinessName = "Awaiting Review Repairs",
            Description = "Pending provider for dashboard tests.",
            Address = TestAddresses.SardarpuraDisplay,
            Country = "India",
            State = "Rajasthan",
            City = "Jodhpur",
            PinCode = "342001",
            Area = "Sardarpura",
            Building = "18 Demo House",
            Latitude = 26.27m,
            Longitude = 73.01m,
            ServiceRadiusKm = 10,
            VerificationStatus = VerificationStatus.PendingVerification
        };
        dbContext.ProviderProfiles.Add(profile);
        await dbContext.SaveChangesAsync();
        return profile.Id;
    }

    private async Task<BookingResponse> BookAsync(string customerEmail, int dayOffset, int hour)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(customerEmail, "AC Not Cooling", dayOffset, hour);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        return await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
    }

    private async Task CompleteAsync(string customerEmail, BookingResponse booking, int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 11, minute: 45);
        var customerBooking = (await _api.GetCustomerBookingsAsync(customerEmail))
            .Single(candidate => candidate.Id == booking.Id);
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, customerBooking.StartOtp!);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        var completed = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
    }

    private static string ToMonth(DateOnly date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
