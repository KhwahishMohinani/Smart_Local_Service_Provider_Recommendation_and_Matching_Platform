using System.Net;
using SmartService.Tests.Auth;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Bookings;

/// <summary>
/// Each test books on its own day so CoolAir's bookings from one test never collide with another's.
/// CoolAir sits at the customer's geocoded address and works 09:00–19:00 every day.
/// </summary>
public sealed class MatchingApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly BookingApiClient _api;

    public MatchingApiTests(SmartServiceApiFactory factory)
    {
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task CreatingARequest_OffersItToTheTopProvider_WithAFifteenMinuteWindow()
    {
        _api.PinClock(dayOffset: 3, hour: 7, minute: 0);

        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 3, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);

        Assert.Equal("Matching", request.Status);
        Assert.Equal("AC Not Cooling", offer.ServiceName);
        Assert.Equal(_api.UtcNow.AddMinutes(15), offer.ExpiresAtUtc);
    }

    [Fact]
    public async Task AcceptingAnOffer_BooksTheProvider_AndShowsTheCustomerWhyTheyWereMatched()
    {
        _api.PinClock(dayOffset: 4, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 4, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);

        var booking = await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
        var updatedRequest = await _api.GetRequestAsync(Customer, request.Id);
        var customerBookings = await _api.GetCustomerBookingsAsync(Customer);

        Assert.Equal("Accepted", booking.Status);
        Assert.Equal("CoolAir Services", booking.ProviderBusinessName);
        Assert.Equal("Demo Customer", booking.CustomerName);
        Assert.Equal(BookingApiClient.PlatformDate(4).ToDateTime(new TimeOnly(12, 0)), booking.SlotStart);
        Assert.Equal(booking.SlotStart.AddHours(1), booking.SlotEnd);
        var created = Assert.Single(booking.History);
        Assert.Null(created.FromStatus);
        Assert.Equal("Accepted", created.ToStatus);
        Assert.Equal("Provider", created.ChangedBy);

        Assert.Equal("Booked", updatedRequest.Status);
        Assert.NotNull(updatedRequest.MatchedProvider);
        Assert.Equal("CoolAir Services", updatedRequest.MatchedProvider.BusinessName);
        Assert.NotEmpty(updatedRequest.MatchedProvider.Reasons);
        Assert.Contains(customerBookings, candidate => candidate.Id == booking.Id);
        Assert.Null(await _api.FindOfferAsync(CoolAir, request.Id));
    }

    [Fact]
    public async Task DecliningAnOffer_PassesTheRequestToTheNextRankedProvider()
    {
        await _api.EnsureQuickCoolAsync();
        _api.PinClock(dayOffset: 5, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 5, hour: 12);

        Assert.Null(await _api.FindOfferAsync(QuickCool, request.Id));
        var coolAirOffer = await _api.GetOfferAsync(CoolAir, request.Id);
        var declineResponse = await _api.DeclineAsync(CoolAir, coolAirOffer.OfferId);
        var quickCoolOffer = await _api.GetOfferAsync(QuickCool, request.Id);
        var booking = await _api.AcceptSuccessfullyAsync(QuickCool, quickCoolOffer.OfferId);

        Assert.Equal(HttpStatusCode.NoContent, declineResponse.StatusCode);
        Assert.Equal("QuickCool Repairs", booking.ProviderBusinessName);
        Assert.Equal("Booked", (await _api.GetRequestAsync(Customer, request.Id)).Status);
    }

    [Fact]
    public async Task AnExpiredOffer_CannotBeAccepted_AndTheLastTimeoutMarksNoProviderFound()
    {
        _api.PinClock(dayOffset: 6, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 6, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);

        _api.AdvanceClock(TimeSpan.FromMinutes(15));
        var lateAccept = await _api.AcceptAsync(CoolAir, offer.OfferId);
        await _api.ProcessDueWorkAsync();

        Assert.Equal(HttpStatusCode.BadRequest, lateAccept.StatusCode);
        Assert.Equal("This request is no longer available.", await ReadMessageAsync(lateAccept));
        Assert.Equal("NoProviderFound", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Equal(0, await _api.CountActiveBookingsAsync(request.Id));
    }

    [Fact]
    public async Task ANextOffer_IsCutShortAtTheCutoff_AndTheCutoffEndsMatching()
    {
        await _api.EnsureQuickCoolAsync();
        // For a 10:00 slot the cutoff is 08:00. Create at the earliest allowed time, 07:45.
        _api.PinClock(dayOffset: 7, hour: 7, minute: 45);
        var request = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 7, hour: 10);
        var coolAirOffer = await _api.GetOfferAsync(CoolAir, request.Id);

        _api.AdvanceClock(TimeSpan.FromMinutes(10));
        await _api.DeclineAsync(CoolAir, coolAirOffer.OfferId);
        var quickCoolOffer = await _api.GetOfferAsync(QuickCool, request.Id);
        var cutoffUtc = TimeZoneInfo.ConvertTimeToUtc(
            BookingApiClient.PlatformDate(7).ToDateTime(new TimeOnly(8, 0)),
            SmartServiceApiFactory.PlatformTimeZone);

        Assert.Equal(cutoffUtc, coolAirOffer.ExpiresAtUtc);
        Assert.Equal(cutoffUtc, quickCoolOffer.ExpiresAtUtc);

        _api.AdvanceClock(TimeSpan.FromMinutes(5));
        await _api.ProcessDueWorkAsync();

        Assert.Equal("NoProviderFound", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Null(await _api.FindOfferAsync(QuickCool, request.Id));
    }

    [Fact]
    public async Task TwoSimultaneousAcceptsOfTheSameOffer_CreateExactlyOneBooking()
    {
        _api.PinClock(dayOffset: 8, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 8, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);

        var responses = await Task.WhenAll(
            _api.AcceptAsync(CoolAir, offer.OfferId),
            _api.AcceptAsync(CoolAir, offer.OfferId));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.BadRequest);
        Assert.Equal(1, await _api.CountActiveBookingsAsync(request.Id));
    }

    [Fact]
    public async Task AcceptingTwoRequestsForTheSameHourAtOnce_BooksOnlyOne_AndPassesTheOtherOn()
    {
        _api.PinClock(dayOffset: 9, hour: 7, minute: 0);
        var otherCustomer = await _api.RegisterCustomerAsync();
        var first = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 9, hour: 12);
        var second = await _api.CreateRequestAsync(otherCustomer, "AC Installation", dayOffset: 9, hour: 12);
        var firstOffer = await _api.GetOfferAsync(CoolAir, first.Id);
        var secondOffer = await _api.GetOfferAsync(CoolAir, second.Id);

        var responses = await Task.WhenAll(
            _api.AcceptAsync(CoolAir, firstOffer.OfferId),
            _api.AcceptAsync(CoolAir, secondOffer.OfferId));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var rejected = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.BadRequest);
        Assert.Contains("already have a booking at this time", await ReadMessageAsync(rejected));

        var statuses = new[]
        {
            (await _api.GetRequestAsync(Customer, first.Id)).Status,
            (await _api.GetRequestAsync(otherCustomer, second.Id)).Status
        };
        Assert.Contains("Booked", statuses);
        Assert.Contains("NoProviderFound", statuses);
    }

    [Fact]
    public async Task ProvidersOutsideWorkingHoursOrOnTimeOff_AreNotOffered()
    {
        _api.PinClock(dayOffset: 10, hour: 7, minute: 0);
        var afterHours = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 10, hour: 20);

        var addTimeOff = await _api.SendAsync(
            HttpMethod.Post,
            "/api/providers/me/availability/time-off",
            CoolAir,
            new SmartService.Application.Availability.Dtos.AddTimeOffRequest(
                BookingApiClient.PlatformDate(10).ToDateTime(new TimeOnly(11, 0)),
                BookingApiClient.PlatformDate(10).ToDateTime(new TimeOnly(14, 0)),
                "Family function"));
        Assert.Equal(HttpStatusCode.OK, addTimeOff.StatusCode);
        var duringTimeOff = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 10, hour: 12);
        var afterTimeOff = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 10, hour: 15);

        Assert.Equal("NoProviderFound", afterHours.Status);
        Assert.Equal("NoProviderFound", duringTimeOff.Status);
        Assert.Equal("Matching", afterTimeOff.Status);
        Assert.NotNull(await _api.FindOfferAsync(CoolAir, afterTimeOff.Id));
    }

    [Fact]
    public async Task AProviderWithABookingAtThatHour_IsNotOfferedAnotherRequestForIt()
    {
        _api.PinClock(dayOffset: 11, hour: 7, minute: 0);
        var first = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 11, hour: 12);
        await _api.AcceptSuccessfullyAsync(CoolAir, (await _api.GetOfferAsync(CoolAir, first.Id)).OfferId);

        var second = await _api.CreateRequestAsync(Customer, "AC Installation", dayOffset: 11, hour: 12);

        Assert.Equal("NoProviderFound", second.Status);
    }

    [Fact]
    public async Task TimeOff_OverlappingAnAcceptedJob_IsRejected_ButTouchingItsEdgesIsAllowed()
    {
        _api.PinClock(dayOffset: 25, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 25, hour: 12);
        await _api.AcceptSuccessfullyAsync(CoolAir, (await _api.GetOfferAsync(CoolAir, request.Id)).OfferId);
        var day = BookingApiClient.PlatformDate(25);

        var overlapping = await AddTimeOffAsync(day.ToDateTime(new TimeOnly(11, 0)), day.ToDateTime(new TimeOnly(14, 0)));
        var endsAtJobStart = await AddTimeOffAsync(day.ToDateTime(new TimeOnly(9, 0)), day.ToDateTime(new TimeOnly(12, 0)));
        var startsAtJobEnd = await AddTimeOffAsync(day.ToDateTime(new TimeOnly(13, 0)), day.ToDateTime(new TimeOnly(15, 0)));

        Assert.Equal(HttpStatusCode.BadRequest, overlapping.StatusCode);
        var message = await ReadMessageAsync(overlapping);
        Assert.Contains("You have 1 job(s) during this time", message);
        Assert.Contains("12:00", message);
        Assert.Equal(HttpStatusCode.OK, endsAtJobStart.StatusCode);
        Assert.Equal(HttpStatusCode.OK, startsAtJobEnd.StatusCode);
    }

    [Fact]
    public async Task AcceptingAnOffer_AfterTheProviderAddedTimeOffForThatSlot_IsRejected_AndPassedOn()
    {
        _api.PinClock(dayOffset: 26, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 26, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var day = BookingApiClient.PlatformDate(26);
        var timeOff = await AddTimeOffAsync(day.ToDateTime(new TimeOnly(11, 0)), day.ToDateTime(new TimeOnly(14, 0)));
        Assert.Equal(HttpStatusCode.OK, timeOff.StatusCode);

        var accept = await _api.AcceptAsync(CoolAir, offer.OfferId);

        Assert.Equal(HttpStatusCode.BadRequest, accept.StatusCode);
        Assert.Contains("no longer in your availability", await ReadMessageAsync(accept));
        Assert.Equal(0, await _api.CountActiveBookingsAsync(request.Id));
        Assert.Null(await _api.FindOfferAsync(CoolAir, request.Id));
        Assert.NotEqual("Booked", (await _api.GetRequestAsync(Customer, request.Id)).Status);
    }

    private Task<HttpResponseMessage> AddTimeOffAsync(DateTime startsAt, DateTime endsAt) =>
        _api.SendAsync(
            HttpMethod.Post,
            "/api/providers/me/availability/time-off",
            CoolAir,
            new SmartService.Application.Availability.Dtos.AddTimeOffRequest(startsAt, endsAt, "Test"));

    [Fact]
    public async Task CancellingARequestWhileMatching_WithdrawsTheLiveOffer()
    {
        _api.PinClock(dayOffset: 12, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 12, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);

        var cancel = await _api.SendAsync(HttpMethod.Post, $"/api/service-requests/{request.Id}/cancel", Customer);
        var lateAccept = await _api.AcceptAsync(CoolAir, offer.OfferId);

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, lateAccept.StatusCode);
        Assert.Null(await _api.FindOfferAsync(CoolAir, request.Id));
        Assert.Equal("Cancelled", (await _api.GetRequestAsync(Customer, request.Id)).Status);
    }

    [Fact]
    public async Task EditingARequest_WithdrawsTheOldOffer_AndRestartsMatching()
    {
        _api.PinClock(dayOffset: 13, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 13, hour: 12);
        var oldOffer = await _api.GetOfferAsync(CoolAir, request.Id);

        var edit = await _api.SendAsync(
            HttpMethod.Put,
            $"/api/service-requests/{request.Id}",
            Customer,
            await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset: 13, hour: 15));
        var oldAccept = await _api.AcceptAsync(CoolAir, oldOffer.OfferId);
        var newOffer = await _api.GetOfferAsync(CoolAir, request.Id);

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, oldAccept.StatusCode);
        Assert.NotEqual(oldOffer.OfferId, newOffer.OfferId);
        Assert.Equal(new TimeOnly(15, 0), newOffer.PreferredTime);
    }

    [Fact]
    public async Task ABookedRequest_CannotBeEditedOrCancelledAsARequest()
    {
        _api.PinClock(dayOffset: 14, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 14, hour: 12);
        await _api.AcceptSuccessfullyAsync(CoolAir, (await _api.GetOfferAsync(CoolAir, request.Id)).OfferId);

        var cancel = await _api.SendAsync(HttpMethod.Post, $"/api/service-requests/{request.Id}/cancel", Customer);

        Assert.Equal(HttpStatusCode.BadRequest, cancel.StatusCode);
        Assert.Contains("already booked", await ReadMessageAsync(cancel));
    }

    [Fact]
    public async Task AnUnmatchedRequest_ExpiresOnceItsSlotStarts_AndCanNoLongerBeChanged()
    {
        _api.PinClock(dayOffset: 16, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 16, hour: 20);
        Assert.Equal("NoProviderFound", request.Status);

        _api.PinClock(dayOffset: 16, hour: 19, minute: 59);
        await _api.ProcessDueWorkAsync();
        Assert.Equal("NoProviderFound", (await _api.GetRequestAsync(Customer, request.Id)).Status);

        _api.PinClock(dayOffset: 16, hour: 20, minute: 0);
        await _api.ProcessDueWorkAsync();
        var edit = await _api.SendAsync(
            HttpMethod.Put,
            $"/api/service-requests/{request.Id}",
            Customer,
            await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset: 17, hour: 12));
        var cancel = await _api.SendAsync(HttpMethod.Post, $"/api/service-requests/{request.Id}/cancel", Customer);

        Assert.Equal("Expired", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, edit.StatusCode);
        Assert.Contains("expired", await ReadMessageAsync(edit));
        Assert.Equal(HttpStatusCode.BadRequest, cancel.StatusCode);
    }

    [Fact]
    public async Task AnUnmatchedRequestWithAnUpcomingSlot_StaysEditable_AndEditingRestartsMatching()
    {
        _api.PinClock(dayOffset: 18, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 18, hour: 20);
        await _api.ProcessDueWorkAsync();
        Assert.Equal("NoProviderFound", (await _api.GetRequestAsync(Customer, request.Id)).Status);

        var edit = await _api.SendAsync(
            HttpMethod.Put,
            $"/api/service-requests/{request.Id}",
            Customer,
            await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset: 18, hour: 15));

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal("Matching", (await _api.GetRequestAsync(Customer, request.Id)).Status);
        Assert.NotNull(await _api.FindOfferAsync(CoolAir, request.Id));
    }

    [Fact]
    public async Task APreferredDate_CanBeAtMostFourDaysAhead()
    {
        _api.PinClock(dayOffset: 19, hour: 7, minute: 0);

        var lastAllowedDay = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 23, hour: 12);
        var tooFar = await _api.SendAsync(
            HttpMethod.Post,
            "/api/service-requests",
            Customer,
            await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset: 24, hour: 12));
        var editTooFar = await _api.SendAsync(
            HttpMethod.Put,
            $"/api/service-requests/{lastAllowedDay.Id}",
            Customer,
            await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset: 24, hour: 12));

        Assert.Equal("Matching", lastAllowedDay.Status);
        Assert.Equal(HttpStatusCode.BadRequest, tooFar.StatusCode);
        Assert.Equal("Choose a date within the next 4 days.", await ReadMessageAsync(tooFar));
        Assert.Equal(HttpStatusCode.BadRequest, editTooFar.StatusCode);
        Assert.Equal(
            BookingApiClient.PlatformDate(23),
            (await _api.GetRequestAsync(Customer, lastAllowedDay.Id)).PreferredDate);
    }

    [Fact]
    public async Task OffersAreOnlyVisibleAndActionableByTheOfferedProvider()
    {
        await _api.EnsureQuickCoolAsync();
        _api.PinClock(dayOffset: 15, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Gas Refilling", dayOffset: 15, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);

        var otherProviderAccept = await _api.AcceptAsync(QuickCool, offer.OfferId);
        var customerAccept = await _api.AcceptAsync(Customer, offer.OfferId);
        var anonymous = await _api.Http.GetAsync("/api/providers/me/offers");

        Assert.Equal(HttpStatusCode.NotFound, otherProviderAccept.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customerAccept.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }
}
