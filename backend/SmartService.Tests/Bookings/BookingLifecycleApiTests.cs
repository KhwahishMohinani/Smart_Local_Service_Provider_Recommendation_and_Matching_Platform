using System.Net;
using System.Net.Http.Json;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Catalogue;
using SmartService.Tests.Auth;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Bookings;

public sealed class BookingLifecycleApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly BookingApiClient _api;

    public BookingLifecycleApiTests(SmartServiceApiFactory factory)
    {
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task Provider_MovesABookingThroughInProgressToCompleted_AndEveryChangeIsRecorded()
    {
        var booking = await BookAsync(dayOffset: 3);

        var started = await StartWithCustomerOtpAsync(booking, dayOffset: 3);
        var completed = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        var result = await completed.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.NotNull(result);
        Assert.Equal("Completed", result.Status);
        Assert.Equal("Unpaid", result.PaymentStatus);
        Assert.Null(result.PaidAtUtc);
        Assert.Equal(
            ["Accepted", "InProgress", "Completed"],
            result.History.Select(change => change.ToStatus).ToArray());
        Assert.Equal(
            ["(new)", "Accepted", "InProgress"],
            result.History.Select(change => change.FromStatus ?? "(new)").ToArray());

        var paid = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        var paidResult = await paid.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        Assert.NotNull(paidResult);
        Assert.Equal("Paid", paidResult.PaymentStatus);
        Assert.NotNull(paidResult.PaidAtUtc);
    }

    [Fact]
    public async Task Provider_CannotSkipStraightFromAcceptedToCompleted()
    {
        var booking = await BookAsync(dayOffset: 4);

        var response = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("A booking that is accepted cannot be marked completed.", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task UnknownStatus_IsRejected()
    {
        var booking = await BookAsync(dayOffset: 5);

        var response = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Teleported");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Customer_CancellingABooking_CancelsTheRequest_AndFreesTheSlot()
    {
        var booking = await BookAsync(dayOffset: 6);

        var cancel = await _api.CancelBookingAsync(Customer, booking.Id);
        var cancelled = await cancel.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        var rebook = await _api.CreateRequestAsync(Customer, "AC Installation", dayOffset: 6, hour: 12);

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal("Customer", cancelled.History[^1].ChangedBy);
        Assert.Equal("Cancelled", (await _api.GetRequestAsync(Customer, booking.ServiceRequestId)).Status);
        Assert.Equal("Matching", rebook.Status);
        Assert.NotNull(await _api.FindOfferAsync(CoolAir, rebook.Id));
    }

    [Fact]
    public async Task Customer_CannotCancelOnceTheJobHasStarted()
    {
        var booking = await BookAsync(dayOffset: 7);
        await StartWithCustomerOtpAsync(booking, dayOffset: 7);

        var cancel = await _api.CancelBookingAsync(Customer, booking.Id);

        Assert.Equal(HttpStatusCode.BadRequest, cancel.StatusCode);
    }

    [Fact]
    public async Task Provider_CancellingABooking_HandsTheRequestToTheNextProvider()
    {
        await _api.EnsureQuickCoolAsync();
        var booking = await BookAsync(dayOffset: 8, serviceName: "AC Gas Refilling");

        var cancel = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Cancelled");
        var request = await _api.GetRequestAsync(Customer, booking.ServiceRequestId);
        var quickCoolOffer = await _api.FindOfferAsync(QuickCool, booking.ServiceRequestId);

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal("Matching", request.Status);
        Assert.NotNull(quickCoolOffer);
        Assert.Null(await _api.FindOfferAsync(CoolAir, booking.ServiceRequestId));
    }

    [Fact]
    public async Task ACustomerOrProvider_CannotTouchSomeoneElsesBooking()
    {
        await _api.EnsureQuickCoolAsync();
        var booking = await BookAsync(dayOffset: 9);
        var otherCustomer = await _api.RegisterCustomerAsync();

        var otherCustomerCancel = await _api.CancelBookingAsync(otherCustomer, booking.Id);
        var otherProviderUpdate = await _api.UpdateBookingStatusAsync(QuickCool, booking.Id, "InProgress");
        var otherCustomerBookings = await _api.GetCustomerBookingsAsync(otherCustomer);
        var quickCoolBookings = await _api.GetProviderBookingsAsync(QuickCool);
        var coolAirBookings = await _api.GetProviderBookingsAsync(CoolAir);

        Assert.Equal(HttpStatusCode.NotFound, otherCustomerCancel.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherProviderUpdate.StatusCode);
        Assert.DoesNotContain(otherCustomerBookings, candidate => candidate.Id == booking.Id);
        Assert.DoesNotContain(quickCoolBookings, candidate => candidate.Id == booking.Id);
        Assert.Contains(coolAirBookings, candidate => candidate.Id == booking.Id);
    }

    [Fact]
    public async Task PartnerTakeHome_IsShownToTheProvider_AndHiddenFromTheCustomer()
    {
        var booking = await BookAsync(dayOffset: 10);

        var providerView = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);
        var customerView = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal(RateCardCalculator.Calculate(booking.Price).PartnerTakeHome, providerView.PartnerTakeHome);
        Assert.Null(customerView.PartnerTakeHome);
    }

    [Fact]
    public async Task BookingEndpoints_EnforceRoles()
    {
        var providerOnCustomerEndpoint = await _api.SendAsync(HttpMethod.Get, "/api/bookings/my-bookings", CoolAir);
        var customerOnProviderEndpoint = await _api.SendAsync(HttpMethod.Get, "/api/providers/me/bookings", Customer);
        var anonymous = await _api.Http.GetAsync("/api/bookings/my-bookings");

        Assert.Equal(HttpStatusCode.Forbidden, providerOnCustomerEndpoint.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customerOnProviderEndpoint.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private async Task<BookingResponse> BookAsync(int dayOffset, string serviceName = "AC Not Cooling")
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, serviceName, dayOffset, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        return await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
    }

    private async Task<HttpResponseMessage> StartWithCustomerOtpAsync(BookingResponse booking, int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 11, minute: 45);
        var customerBooking = (await _api.GetCustomerBookingsAsync(Customer)).Single(candidate => candidate.Id == booking.Id);
        Assert.False(string.IsNullOrEmpty(customerBooking.StartOtp));
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, customerBooking.StartOtp!);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        return started;
    }
}
