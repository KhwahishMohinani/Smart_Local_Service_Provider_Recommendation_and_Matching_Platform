using System.Net;
using System.Net.Http.Json;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Tests.Auth;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Bookings;

public sealed class BookingPaymentApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly BookingApiClient _api;

    public BookingPaymentApiTests(SmartServiceApiFactory factory)
    {
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task CompletingAJob_LeavesPaymentUnpaid_UntilTheProviderMarksPaid()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 30);

        var started = await StartWithCustomerOtpAsync(customer, booking, dayOffset: 30);
        var completed = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        var unpaid = await completed.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        var customerView = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);
        var providerView = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.NotNull(unpaid);
        Assert.Equal("Completed", unpaid.Status);
        Assert.Equal("Unpaid", unpaid.PaymentStatus);
        Assert.Equal("Unpaid", customerView.PaymentStatus);
        Assert.Equal("Unpaid", providerView.PaymentStatus);
        Assert.Null((await _api.GetStoredBookingAsync(booking.Id)).PaidByUserId);

        var paid = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        var paidResult = await paid.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        Assert.NotNull(paidResult);
        Assert.Equal("Completed", paidResult.Status);
        Assert.Equal("Paid", paidResult.PaymentStatus);
        Assert.NotNull(paidResult.PaidAtUtc);
        Assert.Equal(await _api.GetUserIdAsync(CoolAir), (await _api.GetStoredBookingAsync(booking.Id)).PaidByUserId);
    }

    [Fact]
    public async Task Customer_CannotSendANewRequest_WhileACompletedJobIsUnpaid()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 31);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 31);
        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");

        var blocked = await TryCreateRequestAsync(customer, dayOffset: 32);
        var paid = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        var allowed = await TryCreateRequestAsync(customer, dayOffset: 32);

        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        Assert.Equal(
            "You have a completed job that is still unpaid. Pay the provider offline before sending a new request.",
            await ReadMessageAsync(blocked));
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task Provider_CannotMarkPaid_BeforeTheJobIsCompleted()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 33);

        var beforeStart = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 33);
        var beforeComplete = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);

        Assert.Equal(HttpStatusCode.BadRequest, beforeStart.StatusCode);
        Assert.Equal("Mark the job completed before recording payment.", await ReadMessageAsync(beforeStart));
        Assert.Equal(HttpStatusCode.BadRequest, beforeComplete.StatusCode);
        Assert.Equal("Mark the job completed before recording payment.", await ReadMessageAsync(beforeComplete));
    }

    [Fact]
    public async Task MarkingPaidTwice_IsRejected()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 34);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 34);
        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");

        var first = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        var second = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal("This job is already marked paid.", await ReadMessageAsync(second));
    }

    [Fact]
    public async Task CustomerOrAnotherProvider_CannotMarkSomeoneElsesJobPaid()
    {
        await _api.EnsureQuickCoolAsync();
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 35);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 35);
        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");

        var customerAttempt = await _api.SendAsync(
            HttpMethod.Post,
            $"/api/providers/me/bookings/{booking.Id}/mark-paid",
            customer);
        var otherProvider = await _api.MarkBookingPaidAsync(QuickCool, booking.Id);
        var unpaid = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal(HttpStatusCode.Forbidden, customerAttempt.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherProvider.StatusCode);
        Assert.Equal("Unpaid", unpaid.PaymentStatus);

        await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
    }

    [Fact]
    public async Task AcceptedOrInProgressBookings_HaveNoPaymentStatus()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 36);

        var accepted = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 36);
        var inProgress = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);

        Assert.Null(accepted.PaymentStatus);
        Assert.Null(inProgress.PaymentStatus);

        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
    }

    [Fact]
    public async Task ServiceRequests_IncludeBookingAndPaymentStatus_AfterTheJobMovesOn()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 37);
        var booked = await _api.GetRequestAsync(customer, booking.ServiceRequestId);

        Assert.Equal("Booked", booked.Status);
        Assert.NotNull(booked.MatchedProvider);
        Assert.Equal("Accepted", booked.MatchedProvider.BookingStatus);
        Assert.Null(booked.MatchedProvider.PaymentStatus);

        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 37);
        var inProgress = await _api.GetRequestAsync(customer, booking.ServiceRequestId);
        Assert.Equal("InProgress", inProgress.MatchedProvider!.BookingStatus);

        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        var unpaidList = await GetOwnRequestsAsync(customer);
        var unpaid = unpaidList.Single(candidate => candidate.Id == booking.ServiceRequestId);
        Assert.Equal("Completed", unpaid.MatchedProvider!.BookingStatus);
        Assert.Equal("Unpaid", unpaid.MatchedProvider.PaymentStatus);

        await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        var paid = await _api.GetRequestAsync(customer, booking.ServiceRequestId);
        Assert.Equal("Paid", paid.MatchedProvider!.PaymentStatus);
    }

    [Fact]
    public async Task Admin_CanMarkAnUnpaidJobPaid_SoTheCustomerCanBookAgain()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 38);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 38);
        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");

        var unpaid = await _api.GetUnpaidCompletedBookingsAsync();
        var customerAttempt = await _api.SendAsync(
            HttpMethod.Post,
            $"/api/admin/bookings/{booking.Id}/mark-paid",
            customer);
        var blocked = await TryCreateRequestAsync(customer, dayOffset: 39);
        var adminPaid = await _api.MarkAdminBookingPaidAsync(booking.Id);
        var paidResult = await adminPaid.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        var allowed = await TryCreateRequestAsync(customer, dayOffset: 39);
        var stillUnpaid = await _api.GetUnpaidCompletedBookingsAsync();

        Assert.Contains(unpaid, candidate => candidate.Id == booking.Id);
        Assert.Equal(HttpStatusCode.Forbidden, customerAttempt.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        Assert.Equal(HttpStatusCode.OK, adminPaid.StatusCode);
        Assert.NotNull(paidResult);
        Assert.Equal("Paid", paidResult.PaymentStatus);
        Assert.Equal(await _api.GetUserIdAsync(Admin), (await _api.GetStoredBookingAsync(booking.Id)).PaidByUserId);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.DoesNotContain(stillUnpaid, candidate => candidate.Id == booking.Id);
    }

    private async Task<ServiceRequestResponse[]> GetOwnRequestsAsync(string customerEmail)
    {
        var response = await _api.SendAsync(HttpMethod.Get, "/api/service-requests", customerEmail);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ServiceRequestResponse[]>(JsonOptions))!;
    }

    private async Task<BookingResponse> BookAsync(string customerEmail, int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(customerEmail, "AC Not Cooling", dayOffset, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        return await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
    }

    private async Task<HttpResponseMessage> StartWithCustomerOtpAsync(
        string customerEmail,
        BookingResponse booking,
        int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 11, minute: 45);
        var customerBooking = (await _api.GetCustomerBookingsAsync(customerEmail))
            .Single(candidate => candidate.Id == booking.Id);
        Assert.False(string.IsNullOrEmpty(customerBooking.StartOtp));
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, customerBooking.StartOtp!);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        return started;
    }

    private async Task<HttpResponseMessage> TryCreateRequestAsync(string customerEmail, int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        return await _api.SendAsync(
            HttpMethod.Post,
            "/api/service-requests",
            customerEmail,
            await _api.BuildRequestBodyAsync("AC Not Cooling", dayOffset, hour: 12));
    }
}
