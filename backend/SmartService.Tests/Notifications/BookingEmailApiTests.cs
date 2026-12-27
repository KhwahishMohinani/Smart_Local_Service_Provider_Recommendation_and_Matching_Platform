using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Notifications;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Infrastructure.Persistence;
using SmartService.Tests.Auth;
using SmartService.Tests.Bookings;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Notifications;

public sealed class BookingEmailApiTests : IClassFixture<SmartServiceApiFactory>, IAsyncLifetime
{
    private const string Service = "AC Not Cooling";

    private readonly SmartServiceApiFactory _factory;
    private readonly BookingApiClient _api;

    public BookingEmailApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new BookingApiClient(factory);
    }

    public async Task InitializeAsync()
    {
        _factory.Emails.ShouldFail = false;
        _factory.Emails.Clear();
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().EmailNotifications.ExecuteDeleteAsync();
    }

    public Task DisposeAsync()
    {
        _factory.Emails.ShouldFail = false;
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ANewOffer_IsEmailedToTheProvider_AndConfirmationToTheCustomer()
    {
        _api.PinClock(dayOffset: 3, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, Service, dayOffset: 3, hour: 12);

        var offerEmail = Assert.Single(await DispatchAsync());
        Assert.Equal(CoolAir, offerEmail.Recipient.Address);
        Assert.Equal($"New job request: {Service}", offerEmail.Subject);

        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var booking = await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);

        var confirmation = Assert.Single(await DispatchAsync());
        Assert.Equal(Customer, confirmation.Recipient.Address);
        Assert.Equal($"Booking confirmed: {Service}", confirmation.Subject);
        Assert.Contains($"/bookings/{booking.Id}", confirmation.TextBody);
        Assert.DoesNotContain("Start code:", confirmation.TextBody);
    }

    [Fact]
    public async Task AnOutdatedOffer_IsSkipped_AndTheCustomerHearsThatNoProviderWasFound()
    {
        _api.PinClock(dayOffset: 4, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, Service, dayOffset: 4, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        await _api.DeclineAsync(CoolAir, offer.OfferId);

        var email = Assert.Single(await DispatchAsync());

        Assert.Equal(Customer, email.Recipient.Address);
        Assert.Equal($"No provider available for {Service}", email.Subject);
    }

    [Fact]
    public async Task Cancellations_AreEmailedToTheOtherParty()
    {
        var first = await BookAsync(dayOffset: 5);
        await _api.CancelBookingAsync(Customer, first.Id);
        var toProvider = Assert.Single(await DispatchAsync());
        Assert.Equal(CoolAir, toProvider.Recipient.Address);
        Assert.Equal($"Job cancelled: {Service}", toProvider.Subject);

        var second = await BookAsync(dayOffset: 6);
        await _api.UpdateBookingStatusAsync(CoolAir, second.Id, "Cancelled");
        var emails = await DispatchAsync();
        Assert.Contains(emails, email =>
            email.Recipient.Address == Customer && email.Subject == $"Booking cancelled: {Service}");
    }

    [Fact]
    public async Task TheStartCode_IsEmailedOnlyToTheCustomer_AndTheJobLifecycleFollows()
    {
        var booking = await BookAsync(dayOffset: 7);
        _api.PinClock(dayOffset: 7, hour: 11, minute: 45);
        await _api.ProcessDueWorkAsync();
        await _api.GetCustomerBookingsAsync(Customer);
        var code = (await _api.GetStoredBookingAsync(booking.Id)).StartOtp!;

        var codeEmail = Assert.Single(await DispatchAsync());
        Assert.Equal(Customer, codeEmail.Recipient.Address);
        Assert.Contains($"Start code: {code}", codeEmail.TextBody);

        await _api.StartBookingAsync(CoolAir, booking.Id, code);
        Assert.Empty(await DispatchAsync());

        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        Assert.Equal($"Job completed: {Service}", Assert.Single(await DispatchAsync()).Subject);

        await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        var paid = Assert.Single(await DispatchAsync());
        Assert.Equal(Customer, paid.Recipient.Address);
        Assert.Equal($"Payment recorded: {Service}", paid.Subject);
    }

    [Fact]
    public async Task RepeatedStartCodeChanges_SendOneDelayedEmail_WithTheLatestCode()
    {
        var booking = await BookAsync(dayOffset: 8);
        _api.PinClock(dayOffset: 8, hour: 11, minute: 45);
        await _api.ProcessDueWorkAsync();
        Assert.Single(await DispatchAsync());

        await _api.RegenerateStartCodeAsync(Customer, booking.Id);
        var latest = await (await _api.RegenerateStartCodeAsync(Customer, booking.Id))
            .Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        Assert.Empty(await DispatchAsync());

        _api.AdvanceClock(EmailNotificationService.RepeatCooldown);
        var email = Assert.Single(await DispatchAsync());
        Assert.Contains($"Start code: {latest!.StartOtp}", email.TextBody);
    }

    [Fact]
    public async Task AMissedStart_IsEmailedToBothParties()
    {
        await BookAsync(dayOffset: 9);
        _api.PinClock(dayOffset: 9, hour: 13, minute: 31);
        await _api.ProcessDueWorkAsync();

        var emails = await DispatchAsync();

        Assert.Contains(emails, email => email.Recipient.Address == Customer && email.Subject == $"Booking closed: {Service}");
        Assert.Contains(emails, email => email.Recipient.Address == CoolAir && email.Subject == $"Job closed: {Service}");
    }

    [Fact]
    public async Task AFailedSend_IsRetried_AndThenGivenUp()
    {
        var booking = await BookAsync(dayOffset: 10);
        await _api.CancelBookingAsync(Customer, booking.Id);
        _factory.Emails.ShouldFail = true;

        await _factory.DispatchEmailsAsync();
        var pending = await FindNotificationAsync(EmailNotificationType.BookingCancelledByCustomer, booking.Id);
        Assert.Equal(EmailNotificationStatus.Pending, pending.Status);
        Assert.Equal(1, pending.Attempts);

        for (var attempt = 1; attempt < EmailDispatcher.MaxAttempts; attempt++)
        {
            _api.AdvanceClock(TimeSpan.FromMinutes(5));
            await _factory.DispatchEmailsAsync();
        }

        var failed = await FindNotificationAsync(EmailNotificationType.BookingCancelledByCustomer, booking.Id);
        Assert.Equal(EmailNotificationStatus.Failed, failed.Status);
        Assert.Equal(EmailDispatcher.MaxAttempts, failed.Attempts);
    }

    [Fact]
    public async Task ARejectedChange_QueuesNoEmail()
    {
        var booking = await BookAsync(dayOffset: 11);

        var response = await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await DispatchAsync());
    }

    private async Task<BookingResponse> BookAsync(int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(Customer, Service, dayOffset, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        var booking = await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
        await DispatchAsync();
        return booking;
    }

    private async Task<IReadOnlyList<EmailMessage>> DispatchAsync()
    {
        _factory.Emails.Clear();
        await _factory.DispatchEmailsAsync();
        return _factory.Emails.Sent;
    }

    private async Task<EmailNotification> FindNotificationAsync(EmailNotificationType type, int referenceId)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .EmailNotifications
            .AsNoTracking()
            .SingleAsync(notification => notification.Type == type && notification.ReferenceId == referenceId);
    }
}
