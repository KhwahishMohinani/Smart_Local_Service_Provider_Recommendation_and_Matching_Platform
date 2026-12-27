using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Availability;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Matching;
using SmartService.Application.Recommendations;
using SmartService.Application.Recommendations.Dtos;
using SmartService.Application.ServiceRequests;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Infrastructure.Persistence;
using SmartService.Tests.Auth;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Bookings;

public sealed class MatchingReliabilityTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly SmartServiceApiFactory _factory;
    private readonly BookingApiClient _api;

    public MatchingReliabilityTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task CancellingAStaleRequest_AfterAProviderAccepted_KeepsTheBooking()
    {
        _api.PinClock(dayOffset: 40, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 40, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var customerId = await GetUserIdAsync(Customer);

        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IServiceRequestService>();
        await service.GetOwnRequestAsync(customerId, request.Id, CancellationToken.None);
        await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => service.CancelOwnRequestAsync(customerId, request.Id, CancellationToken.None));

        Assert.Contains("just accepted", exception.Message);
        Assert.Equal("Booked", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Equal(1, await _api.CountActiveBookingsAsync(request.Id));
    }

    [Fact]
    public async Task EditingAStaleRequest_AfterTheOfferMovedOn_IsRejectedAsAConflict()
    {
        await _api.EnsureQuickCoolAsync();
        _api.PinClock(dayOffset: 41, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 41, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var customerId = await GetUserIdAsync(Customer);
        var unchanged = await _api.BuildRequestBodyAsync("AC Gas Refilling", dayOffset: 41, hour: 12);

        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IServiceRequestService>();
        await service.GetOwnRequestAsync(customerId, request.Id, CancellationToken.None);
        Assert.Equal(HttpStatusCode.NoContent, (await _api.DeclineAsync(CoolAir, offer.OfferId)).StatusCode);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => service.UpdateOwnRequestAsync(customerId, request.Id, unchanged, CancellationToken.None));

        Assert.NotNull(await _api.FindOfferAsync(QuickCool, request.Id));
    }

    [Fact]
    public async Task AcceptingALiveOffer_OnARequestThatIsNoLongerMatching_IsRejected()
    {
        _api.PinClock(dayOffset: 42, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 42, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        await WithDbAsync(db => db.ServiceRequests
            .Where(candidate => candidate.Id == request.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.Status, ServiceRequestStatus.Cancelled)));

        var accept = await _api.AcceptAsync(CoolAir, offer.OfferId);

        Assert.Equal(HttpStatusCode.BadRequest, accept.StatusCode);
        Assert.Equal("This request is no longer available.", await ReadMessageAsync(accept));
        Assert.Equal("Cancelled", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Equal(0, await _api.CountActiveBookingsAsync(request.Id));
    }

    [Fact]
    public async Task AcceptingAnOfferFromAnEarlierMatchingRound_IsRejected()
    {
        _api.PinClock(dayOffset: 43, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 43, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        await WithDbAsync(db => db.ServiceRequests
            .Where(candidate => candidate.Id == request.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                candidate => candidate.MatchingRound,
                candidate => candidate.MatchingRound + 1)));

        var accept = await _api.AcceptAsync(CoolAir, offer.OfferId);

        Assert.Equal(HttpStatusCode.BadRequest, accept.StatusCode);
        Assert.Equal("Matching", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Equal(0, await _api.CountActiveBookingsAsync(request.Id));
    }

    [Fact]
    public async Task AFailedHandoff_LeavesTheOriginalOfferLive()
    {
        await _api.EnsureQuickCoolAsync();
        _api.PinClock(dayOffset: 44, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 44, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var providerId = await GetUserIdAsync(CoolAir);

        using (var scope = _factory.Services.CreateScope())
        {
            var matching = CreateMatchingService(scope.ServiceProvider, new FailingAvailabilityChecker(_ => true));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => matching.DeclineOfferAsync(providerId, offer.OfferId, CancellationToken.None));
        }

        Assert.Equal(offer.OfferId, (await _api.GetOfferAsync(CoolAir, request.Id)).OfferId);
    }

    [Fact]
    public async Task AFailedHandoffAfterAProviderCancels_KeepsTheBooking()
    {
        await _api.EnsureQuickCoolAsync();
        _api.PinClock(dayOffset: 45, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 45, hour: 12);
        var booking = await _api.AcceptSuccessfullyAsync(CoolAir, (await _api.GetOfferAsync(CoolAir, request.Id)).OfferId);
        var providerId = await GetUserIdAsync(CoolAir);

        using (var scope = _factory.Services.CreateScope())
        {
            var matching = CreateMatchingService(scope.ServiceProvider, new FailingAvailabilityChecker(_ => true));
            var bookings = ActivatorUtilities.CreateInstance<BookingService>(scope.ServiceProvider, (IMatchingService)matching);
            await Assert.ThrowsAsync<InvalidOperationException>(() => bookings.UpdateProviderBookingStatusAsync(
                providerId,
                booking.Id,
                new UpdateBookingStatusRequest("Cancelled"),
                CancellationToken.None));
        }

        Assert.Equal("Booked", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Equal(1, await _api.CountActiveBookingsAsync(request.Id));
    }

    [Fact]
    public async Task AFailedStartOfMatching_DoesNotSaveTheNewRequest()
    {
        _api.PinClock(dayOffset: 46, hour: 7, minute: 0);
        var customerId = await GetUserIdAsync(Customer);
        var body = await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset: 46, hour: 12);

        using (var scope = _factory.Services.CreateScope())
        {
            var matching = ActivatorUtilities.CreateInstance<MatchingService>(
                scope.ServiceProvider,
                (IRecommendationService)new FailingRecommendationService());
            var service = ActivatorUtilities.CreateInstance<ServiceRequestService>(
                scope.ServiceProvider,
                (IMatchingService)matching);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateOwnRequestAsync(customerId, body, CancellationToken.None));
        }

        var saved = await WithDbAsync(db => db.ServiceRequests.CountAsync(request => request.PreferredDate == PlatformDate(46)));
        Assert.Equal(0, saved);
    }

    [Fact]
    public async Task OneFailingOffer_DoesNotStopTheRestOfTheBackgroundRun()
    {
        await _api.EnsureQuickCoolAsync();
        _api.PinClock(dayOffset: 47, hour: 7, minute: 0);
        var failing = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 47, hour: 11);
        var failingOffer = await _api.GetOfferAsync(CoolAir, failing.Id);
        _api.AdvanceClock(TimeSpan.FromMinutes(1));
        var healthy = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 47, hour: 13);
        await _api.GetOfferAsync(CoolAir, healthy.Id);

        _api.AdvanceClock(TimeSpan.FromMinutes(15));
        using (var scope = _factory.Services.CreateScope())
        {
            var matching = CreateMatchingService(
                scope.ServiceProvider,
                new FailingAvailabilityChecker(slotStart => slotStart == PlatformDate(47).ToDateTime(new TimeOnly(11, 0))));
            await matching.ProcessDueWorkAsync(CancellationToken.None);
        }

        var failingStatus = await WithDbAsync(db => db.RequestOffers
            .Where(offer => offer.Id == failingOffer.OfferId)
            .Select(offer => offer.Status)
            .SingleAsync());
        Assert.Equal(RequestOfferStatus.Offered, failingStatus);
        Assert.NotNull(await _api.FindOfferAsync(QuickCool, healthy.Id));
    }

    [Fact]
    public async Task Offers_ReportTheSecondsLeft_ByTheServerClock()
    {
        _api.PinClock(dayOffset: 48, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 48, hour: 12);

        Assert.Equal(15 * 60, (await _api.GetOfferAsync(CoolAir, request.Id)).RemainingSeconds);
        _api.AdvanceClock(TimeSpan.FromMinutes(5));
        Assert.Equal(10 * 60, (await _api.GetOfferAsync(CoolAir, request.Id)).RemainingSeconds);
    }

    [Fact]
    public async Task UtcTimestamps_AreSerializedWithZ_AndLocalSlotsAreNot()
    {
        _api.PinClock(dayOffset: 49, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 49, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var booking = await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);

        var response = await _api.SendAsync(HttpMethod.Get, "/api/bookings/my-bookings", Customer);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var json = document.RootElement.EnumerateArray().Single(item => item.GetProperty("id").GetInt32() == booking.Id);

        Assert.EndsWith("Z", json.GetProperty("createdAtUtc").GetString());
        Assert.EndsWith("Z", json.GetProperty("updatedAtUtc").GetString());
        Assert.EndsWith("Z", json.GetProperty("history")[0].GetProperty("changedAtUtc").GetString());
        Assert.DoesNotContain("Z", json.GetProperty("slotStart").GetString());
        Assert.Equal(DateTimeKind.Utc, offer.ExpiresAtUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, (await _api.GetRequestAsync(Customer, request.Id)).CreatedAtUtc.Kind);
    }

    private static MatchingService CreateMatchingService(IServiceProvider services, IProviderAvailabilityChecker checker) =>
        ActivatorUtilities.CreateInstance<MatchingService>(services, checker);

    private Task<string> GetUserIdAsync(string email) =>
        WithDbAsync(db => db.Users.Where(user => user.Email == email).Select(user => user.Id).SingleAsync());

    private async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = _factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private sealed class FailingAvailabilityChecker(Func<DateTime, bool> shouldFail) : IProviderAvailabilityChecker
    {
        public Task<bool> IsFreeAsync(ProviderProfile provider, DateTime slotStart, CancellationToken cancellationToken) =>
            shouldFail(slotStart)
                ? throw new InvalidOperationException("Simulated failure.")
                : Task.FromResult(true);
    }

    private sealed class FailingRecommendationService : IRecommendationService
    {
        public Task<IReadOnlyList<RecommendedProviderResponse>> RankAsync(
            ServiceRequest serviceRequest,
            CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Simulated failure.");
    }
}
