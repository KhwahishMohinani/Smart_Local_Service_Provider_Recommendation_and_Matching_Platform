using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Domain.Enums;
using SmartService.Tests.Auth;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Bookings;

public sealed class BookingStartApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly SmartServiceApiFactory _factory;
    private readonly BookingApiClient _api;

    public BookingStartApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task StartCode_IsHiddenUntilTheArrivalWindow_AndNeverShownToTheProvider()
    {
        var booking = await BookAsync(dayOffset: 20);

        var beforeWindow = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        var providerBefore = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);

        Assert.Null(beforeWindow.StartOtp);
        Assert.False(beforeWindow.IsStartWindowOpen);
        Assert.Null(providerBefore.StartOtp);

        _api.PinClock(dayOffset: 20, hour: 11, minute: 45);
        var duringWindow = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        var providerDuring = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);

        Assert.True(duringWindow.IsStartWindowOpen);
        Assert.True(duringWindow.StartOtp is { Length: 4 });
        Assert.Null(providerDuring.StartOtp);
        Assert.True(providerDuring.IsStartWindowOpen);
    }

    [Fact]
    public async Task Provider_CannotStartBeforeTheWindow_OrByPatchingStatus()
    {
        var booking = await BookAsync(dayOffset: 21);

        var tooEarly = await _api.StartBookingAsync(CoolAir, booking.Id, "1234");
        var patched = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "InProgress");

        Assert.Equal(HttpStatusCode.BadRequest, tooEarly.StatusCode);
        Assert.Equal("This job can be started from 15 minutes before the booked slot.", await ReadMessageAsync(tooEarly));
        Assert.Equal(HttpStatusCode.BadRequest, patched.StatusCode);
        Assert.Equal("Enter the customer's 4-digit start code to begin this job.", await ReadMessageAsync(patched));
    }

    [Fact]
    public async Task Provider_StartsTheJob_OnlyWithTheCustomerStartCode()
    {
        var booking = await BookAsync(dayOffset: 22);
        _api.PinClock(dayOffset: 22, hour: 12, minute: 0);
        var otp = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id).StartOtp;
        Assert.False(string.IsNullOrEmpty(otp));

        var wrong = await _api.StartBookingAsync(CoolAir, booking.Id, "0000" == otp ? "1111" : "0000");
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, otp!);
        var result = await started.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal("The start code is incorrect.", await ReadMessageAsync(wrong));
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        Assert.NotNull(result);
        Assert.Equal("InProgress", result.Status);
        Assert.Null(result.StartOtp);
        Assert.NotNull(result.StartedAtUtc);
        var stored = await _api.GetStoredBookingAsync(booking.Id);
        Assert.Null(stored.StartOtp);
        Assert.Equal(0, stored.StartOtpFailedAttempts);
    }

    [Fact]
    public async Task ParallelStartCodeGuesses_CannotExceedTheAttemptLimit()
    {
        var booking = await BookAsync(dayOffset: 25);
        _api.PinClock(dayOffset: 25, hour: 12, minute: 0);
        var otp = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id).StartOtp!;
        var wrongOtp = otp == "0000" ? "1111" : "0000";

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 12).Select(_ => _api.StartBookingAsync(CoolAir, booking.Id, wrongOtp)));
        var messages = await Task.WhenAll(responses.Select(ReadMessageAsync));
        var correctAfterLock = await _api.StartBookingAsync(CoolAir, booking.Id, otp);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode));
        Assert.True(messages.Count(message => message == "The start code is incorrect.") < BookingStartRules.MaxFailedAttempts);
        Assert.All(messages, message => Assert.Contains(
            message,
            new[] { "The start code is incorrect.", "Too many incorrect start codes. This job can no longer be started." }));
        Assert.Equal(BookingStartRules.MaxFailedAttempts, (await _api.GetStoredBookingAsync(booking.Id)).StartOtpFailedAttempts);
        Assert.Equal(HttpStatusCode.BadRequest, correctAfterLock.StatusCode);
    }

    [Fact]
    public async Task IssuingAStartCodeTwice_KeepsTheFirstCode()
    {
        var booking = await BookAsync(dayOffset: 26);
        _api.PinClock(dayOffset: 26, hour: 12, minute: 0);

        using var first = _factory.Services.CreateScope();
        using var second = _factory.Services.CreateScope();
        var firstStore = first.ServiceProvider.GetRequiredService<IBookingStore>();
        var secondStore = second.ServiceProvider.GetRequiredService<IBookingStore>();
        var firstView = await firstStore.FindByIdAsync(booking.Id, CancellationToken.None);
        var secondView = await secondStore.FindByIdAsync(booking.Id, CancellationToken.None);
        Assert.Null(firstView!.StartOtp);
        Assert.Null(secondView!.StartOtp);

        await firstStore.IssueStartOtpIfMissingAsync(booking.Id, "1234", CancellationToken.None);
        await secondStore.IssueStartOtpIfMissingAsync(booking.Id, "5678", CancellationToken.None);

        Assert.Equal("1234", firstView.StartOtp);
        Assert.Equal("1234", secondView.StartOtp);
        Assert.Equal("1234", (await _api.GetStoredBookingAsync(booking.Id)).StartOtp);
    }

    [Fact]
    public async Task LoadingBookingsOrRequests_OnlyRefreshesTheCallersOwnBookings()
    {
        await _api.EnsureQuickCoolAsync();
        var otherCustomer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(dayOffset: 28);
        var otherRequest = await _api.CreateRequestAsync(otherCustomer, "AC Not Cooling", dayOffset: 28, hour: 15);

        _api.PinClock(dayOffset: 28, hour: 12, minute: 0);
        await _api.GetCustomerBookingsAsync(otherCustomer);
        await _api.GetProviderBookingsAsync(QuickCool);
        Assert.Null((await _api.GetStoredBookingAsync(booking.Id)).StartOtp);

        _api.PinClock(dayOffset: 28, hour: 13, minute: 31);
        await _api.GetCustomerBookingsAsync(otherCustomer);
        await _api.GetProviderBookingsAsync(QuickCool);
        await _api.GetRequestAsync(otherCustomer, otherRequest.Id);
        Assert.Equal(HttpStatusCode.OK, (await _api.SendAsync(HttpMethod.Get, "/api/service-requests", otherCustomer)).StatusCode);
        Assert.Equal(BookingStatus.Accepted, (await _api.GetStoredBookingAsync(booking.Id)).Status);

        var request = await _api.GetRequestAsync(Customer, booking.ServiceRequestId);
        Assert.Equal("Expired", request.Status);
        Assert.Equal("Cancelled", request.MatchedProvider!.BookingStatus);
    }

    [Fact]
    public async Task AnExpiredRequest_AfterTheProviderCancelled_ShowsNoMatchedProvider()
    {
        var booking = await BookAsync(dayOffset: 29);
        var cancelled = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Cancelled");
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        _api.PinClock(dayOffset: 29, hour: 13, minute: 31);
        await _api.ProcessDueWorkAsync();
        var request = await _api.GetRequestAsync(Customer, booking.ServiceRequestId);
        var customerView = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        var providerView = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal("Expired", request.Status);
        Assert.Null(request.MatchedProvider);
        Assert.False(customerView.HasStartWindowClosed);
        Assert.False(providerView.HasStartWindowClosed);
    }

    [Fact]
    public async Task ALockedStartCode_CannotStartTheJob_EvenWithTheCorrectCode()
    {
        var booking = await BookAsync(dayOffset: 24);
        _api.PinClock(dayOffset: 24, hour: 11, minute: 50);
        var original = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id).StartOtp;
        Assert.False(string.IsNullOrEmpty(original));

        HttpResponseMessage? lastFailure = null;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            lastFailure = await _api.StartBookingAsync(CoolAir, booking.Id, original == "0000" ? "1111" : "0000");
        }

        var locked = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, original!);
        var stillLocked = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal(HttpStatusCode.BadRequest, lastFailure!.StatusCode);
        Assert.Equal("Too many incorrect start codes. This job can no longer be started.", await ReadMessageAsync(lastFailure));
        Assert.True(locked.IsStartOtpLocked);
        Assert.Equal(original, locked.StartOtp);
        Assert.Equal(HttpStatusCode.BadRequest, started.StatusCode);
        Assert.Equal("Too many incorrect start codes. This job can no longer be started.", await ReadMessageAsync(started));
        Assert.Equal("Accepted", stillLocked.Status);
        Assert.True(stillLocked.IsStartOtpLocked);
        Assert.Equal(original, stillLocked.StartOtp);
    }

    [Fact]
    public async Task Provider_CannotStartAfterTheWindowCloses()
    {
        var booking = await BookAsync(dayOffset: 27);
        _api.PinClock(dayOffset: 27, hour: 13, minute: 31);

        var response = await _api.StartBookingAsync(CoolAir, booking.Id, "1234");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The start window for this job has closed.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task AMissedStart_CancelsTheBooking_ExpiresTheRequest_AndLetsTheCustomerBookAgain()
    {
        var booking = await BookAsync(dayOffset: 40);
        _api.PinClock(dayOffset: 40, hour: 13, minute: 30);
        await _api.ProcessDueWorkAsync();
        Assert.Equal("Accepted", (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id).Status);

        _api.PinClock(dayOffset: 40, hour: 13, minute: 31);
        await _api.ProcessDueWorkAsync();

        var closed = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        var request = await _api.GetRequestAsync(Customer, booking.ServiceRequestId);
        var start = await _api.StartBookingAsync(CoolAir, booking.Id, "1234");
        _api.PinClock(dayOffset: 42, hour: 7, minute: 0);
        var replacement = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset: 42, hour: 12);

        Assert.Equal("Cancelled", closed.Status);
        Assert.True(closed.HasStartWindowClosed);
        Assert.Null(closed.StartOtp);
        Assert.Equal("System", closed.History[^1].ChangedBy);
        Assert.Equal("Expired", request.Status);
        Assert.NotNull(request.MatchedProvider);
        Assert.Equal("Cancelled", request.MatchedProvider.BookingStatus);
        Assert.Equal(HttpStatusCode.BadRequest, start.StatusCode);
        Assert.Equal("Matching", replacement.Status);
        Assert.Equal(0, await _api.CountActiveBookingsAsync(booking.ServiceRequestId));
    }

    [Fact]
    public async Task AnInProgressJob_IsNotClosedWhenTheStartWindowEnds()
    {
        var booking = await BookAsync(dayOffset: 41);
        _api.PinClock(dayOffset: 41, hour: 11, minute: 45);
        var otp = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id).StartOtp;
        Assert.False(string.IsNullOrEmpty(otp));
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, otp!);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);

        _api.PinClock(dayOffset: 41, hour: 13, minute: 31);
        await _api.ProcessDueWorkAsync();

        var stillRunning = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        Assert.Equal("InProgress", stillRunning.Status);
        Assert.Equal("Booked", (await _api.GetRequestAsync(Customer, booking.ServiceRequestId)).Status);
    }

    private async Task<BookingResponse> BookAsync(int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, "AC Not Cooling", dayOffset, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        return await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
    }
}
