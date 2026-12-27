using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Application.Matching;
using SmartService.Application.Matching.Dtos;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Domain.Identity;
using SmartService.Infrastructure.Identity;
using SmartService.Infrastructure.Persistence;
using SmartService.Tests.Auth;

namespace SmartService.Tests.Bookings;

/// <summary>
/// Shared HTTP helpers for the matching and booking API tests.
/// </summary>
public sealed class BookingApiClient
{
    public const string Customer = "customer@company.com";
    public const string CoolAir = "provider@company.com";
    public const string QuickCool = "quickcool@company.com";
    public const string Admin = "admin@company.com";
    public const string Password = "P@55word12345";

    public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly SmartServiceApiFactory _factory;
    private readonly Dictionary<string, string> _tokens = new(StringComparer.OrdinalIgnoreCase);

    public BookingApiClient(SmartServiceApiFactory factory)
    {
        _factory = factory;
        Http = factory.CreateClient();
    }

    public HttpClient Http { get; }

    public static DateOnly PlatformDate(int dayOffset)
    {
        var platformToday = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, SmartServiceApiFactory.PlatformTimeZone);
        return DateOnly.FromDateTime(platformToday.Date.AddDays(dayOffset));
    }

    public void PinClock(int dayOffset, int hour, int minute)
    {
        var local = PlatformDate(dayOffset).ToDateTime(new TimeOnly(hour, minute));
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, SmartServiceApiFactory.PlatformTimeZone);
        _factory.Clock.Set(new DateTimeOffset(utc, TimeSpan.Zero));
    }

    public void AdvanceClock(TimeSpan duration) => _factory.Clock.Advance(duration);

    public DateTime UtcNow => _factory.Clock.GetUtcNow().UtcDateTime;

    public async Task<ServiceRequestResponse> CreateRequestAsync(
        string customerEmail,
        string serviceName,
        int dayOffset,
        int hour)
    {
        var response = await SendAsync(
            HttpMethod.Post,
            "/api/service-requests",
            customerEmail,
            await BuildRequestBodyAsync(serviceName, dayOffset, hour));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions))!;
    }

    public async Task<SaveServiceRequestRequest> BuildRequestBodyAsync(string serviceName, int dayOffset, int hour)
    {
        var service = await GetCatalogueServiceAsync(serviceName);
        return new SaveServiceRequestRequest(
            service.Id,
            "Need someone to take a look.",
            "Ratanada, Jodhpur",
            PlatformDate(dayOffset),
            new TimeOnly(hour, 0));
    }

    public async Task<ServiceRequestResponse> GetRequestAsync(string customerEmail, int requestId)
    {
        var response = await SendAsync(HttpMethod.Get, $"/api/service-requests/{requestId}", customerEmail);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServiceRequestResponse>(JsonOptions))!;
    }

    public async Task<ProviderOfferResponse[]> GetOffersAsync(string providerEmail)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/providers/me/offers", providerEmail);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProviderOfferResponse[]>(JsonOptions))!;
    }

    public async Task<ProviderOfferResponse?> FindOfferAsync(string providerEmail, int requestId)
    {
        var offers = await GetOffersAsync(providerEmail);
        return offers.SingleOrDefault(offer => offer.ServiceRequestId == requestId);
    }

    public async Task<ProviderOfferResponse> GetOfferAsync(string providerEmail, int requestId)
    {
        var offer = await FindOfferAsync(providerEmail, requestId);
        Assert.NotNull(offer);
        return offer;
    }

    public Task<HttpResponseMessage> AcceptAsync(string providerEmail, int offerId) =>
        SendAsync(HttpMethod.Post, $"/api/providers/me/offers/{offerId}/accept", providerEmail);

    public async Task<BookingResponse> AcceptSuccessfullyAsync(string providerEmail, int offerId)
    {
        var response = await AcceptAsync(providerEmail, offerId);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions))!;
    }

    public Task<HttpResponseMessage> DeclineAsync(string providerEmail, int offerId) =>
        SendAsync(HttpMethod.Post, $"/api/providers/me/offers/{offerId}/decline", providerEmail);

    public Task<HttpResponseMessage> UpdateBookingStatusAsync(string providerEmail, int bookingId, string status) =>
        SendAsync(
            HttpMethod.Patch,
            $"/api/providers/me/bookings/{bookingId}/status",
            providerEmail,
            new UpdateBookingStatusRequest(status));

    public Task<HttpResponseMessage> MarkBookingPaidAsync(string providerEmail, int bookingId) =>
        SendAsync(HttpMethod.Post, $"/api/providers/me/bookings/{bookingId}/mark-paid", providerEmail);

    public Task<HttpResponseMessage> MarkAdminBookingPaidAsync(int bookingId) =>
        SendAsync(HttpMethod.Post, $"/api/admin/bookings/{bookingId}/mark-paid", Admin);

    public async Task<BookingResponse[]> GetUnpaidCompletedBookingsAsync()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/admin/bookings/unpaid", Admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BookingResponse[]>(JsonOptions))!;
    }

    public Task<HttpResponseMessage> StartBookingAsync(string providerEmail, int bookingId, string otp) =>
        SendAsync(
            HttpMethod.Post,
            $"/api/providers/me/bookings/{bookingId}/start",
            providerEmail,
            new StartBookingRequest(otp));

    public Task<HttpResponseMessage> RegenerateStartCodeAsync(string customerEmail, int bookingId) =>
        SendAsync(HttpMethod.Post, $"/api/bookings/{bookingId}/start-code", customerEmail);

    public Task<HttpResponseMessage> CancelBookingAsync(string customerEmail, int bookingId) =>
        SendAsync(HttpMethod.Post, $"/api/bookings/{bookingId}/cancel", customerEmail);

    public Task<HttpResponseMessage> RateBookingAsync(
        string customerEmail,
        int bookingId,
        int stars,
        string? comment = null) =>
        SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{bookingId}/rating",
            customerEmail,
            new RateBookingRequest(stars, comment));

    public async Task<BookingResponse[]> GetCustomerBookingsAsync(string customerEmail)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/bookings/my-bookings", customerEmail);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BookingResponse[]>(JsonOptions))!;
    }

    public async Task<BookingResponse[]> GetProviderBookingsAsync(string providerEmail)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/providers/me/bookings", providerEmail);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BookingResponse[]>(JsonOptions))!;
    }

    public async Task ProcessDueWorkAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IMatchingService>().ProcessDueWorkAsync(CancellationToken.None);
        var bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
        await bookingService.ExpireMissedStartsAsync(CancellationToken.None);
        await bookingService.IssueDueStartOtpsAsync(CancellationToken.None);
    }

    public async Task<int> CountActiveBookingsAsync(int requestId)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await dbContext.Bookings.CountAsync(booking =>
            booking.ServiceRequestId == requestId
            && (booking.Status == BookingStatus.Accepted || booking.Status == BookingStatus.InProgress));
    }

    public async Task<Booking> GetStoredBookingAsync(int bookingId)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await dbContext.Bookings.AsNoTracking().SingleAsync(booking => booking.Id == bookingId);
    }

    public async Task<string> GetUserIdAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await dbContext.Users.Where(user => user.Email == email).Select(user => user.Id).SingleAsync();
    }

    public async Task<string> RegisterCustomerAsync()
    {
        var email = $"customer-{Guid.NewGuid():N}@example.com";
        var response = await Http.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Other Customer", email, "9876543210", Password, UserRoleNames.Customer));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return email;
    }

    /// <summary>
    /// A second verified provider about 2 km from the customer, so CoolAir (at the customer's
    /// address) always ranks first. It only offers AC Gas Refilling.
    /// </summary>
    public async Task EnsureQuickCoolAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(QuickCool) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = QuickCool,
            Email = QuickCool,
            FullName = "Quick Cool Owner",
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        Assert.True((await userManager.CreateAsync(user, Password)).Succeeded);
        await userManager.AddToRoleAsync(user, UserRoleNames.Provider);

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var gasRefilling = await dbContext.Services.SingleAsync(service => service.Name == "AC Gas Refilling");
        dbContext.ProviderProfiles.Add(new ProviderProfile
        {
            UserId = user.Id,
            BusinessName = "QuickCool Repairs",
            Description = "Second AC provider for matching tests.",
            Address = "Paota, Jodhpur",
            Latitude = 26.2569m,
            Longitude = 73.0243m,
            ServiceRadiusKm = 15,
            VerificationStatus = VerificationStatus.Verified,
            IsAvailable = true,
            IsActive = true,
            RateCardAcceptedAtUtc = DateTime.UtcNow,
            CategoryExperiences = [new ProviderCategory { CategoryId = gasRefilling.CategoryId, ExperienceYears = 2 }],
            OfferedServices =
            [
                new ProviderService { ServiceId = gasRefilling.Id, IndicativePrice = gasRefilling.CustomerPrice, IsActive = true }
            ],
            WorkingHours = Enum.GetValues<DayOfWeek>()
                .Select(day => new ProviderWorkingHours
                {
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(19, 0)
                })
                .ToList()
        });
        await dbContext.SaveChangesAsync();
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string email, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync(email));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        return await Http.SendAsync(request);
    }

    public static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("message").GetString() ?? string.Empty;
    }

    private async Task<CatalogueServiceResponse> GetCatalogueServiceAsync(string serviceName)
    {
        var response = await SendAsync(HttpMethod.Get, "/api/catalogue/services", Customer);
        var services = await response.Content.ReadFromJsonAsync<CatalogueServiceResponse[]>(JsonOptions);
        Assert.NotNull(services);
        return services.Single(service => service.Name == serviceName);
    }

    private async Task<string> GetTokenAsync(string email)
    {
        if (_tokens.TryGetValue(email, out var token))
        {
            return token;
        }

        var response = await Http.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);
        _tokens[email] = payload.Token;
        return payload.Token;
    }
}
