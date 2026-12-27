using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;
using SmartService.Infrastructure.Persistence;
using SmartService.Tests.Auth;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Bookings;

public sealed class BookingRatingApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly SmartServiceApiFactory _factory;
    private readonly BookingApiClient _api;

    public BookingRatingApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task Customer_CanRateAPaidCompletedJob_Once()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 50);

        var paidView = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);
        var paidProviderView = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);
        var paidRequestView = await _api.GetRequestAsync(customer, booking.ServiceRequestId);
        Assert.True(paidView.CanRate);
        Assert.Null(paidView.CustomerRatingStars);
        Assert.False(paidProviderView.CanRate);
        Assert.Equal(DateTimeKind.Utc, paidProviderView.PaidAtUtc?.Kind);
        Assert.True(paidRequestView.MatchedProvider!.CanRate);

        var rated = await _api.RateBookingAsync(customer, booking.Id, 5, "  On time and fixed the cooling issue.  ");
        var ratedBooking = await rated.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        var customerView = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);
        var providerView = (await _api.GetProviderBookingsAsync(CoolAir)).Single(candidate => candidate.Id == booking.Id);
        var requestView = await _api.GetRequestAsync(customer, booking.ServiceRequestId);

        Assert.Equal(HttpStatusCode.OK, rated.StatusCode);
        Assert.NotNull(ratedBooking);
        Assert.Equal(5, ratedBooking.CustomerRatingStars);
        Assert.Equal("On time and fixed the cooling issue.", ratedBooking.CustomerRatingComment);
        Assert.False(ratedBooking.CanRate);
        Assert.Equal(5, customerView.CustomerRatingStars);
        Assert.Equal(5, providerView.CustomerRatingStars);
        Assert.Equal("On time and fixed the cooling issue.", providerView.CustomerRatingComment);
        Assert.Equal(5, requestView.MatchedProvider!.CustomerRatingStars);
        Assert.False(requestView.MatchedProvider.CanRate);
        Assert.Equal(await ExpectedCoolAirAverageAsync(), await GetCoolAirAverageAsync());
    }

    [Fact]
    public async Task BlankComment_IsStoredWithoutAComment()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 51);

        var rated = await _api.RateBookingAsync(customer, booking.Id, 4, "   ");
        var ratedBooking = await rated.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, rated.StatusCode);
        Assert.NotNull(ratedBooking);
        Assert.Equal(4, ratedBooking.CustomerRatingStars);
        Assert.Null(ratedBooking.CustomerRatingComment);
    }

    [Fact]
    public async Task Customer_CannotRate_UntilTheJobIsCompletedAndPaid()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 52);

        var beforeStart = await _api.RateBookingAsync(customer, booking.Id, 5);
        await StartWithCustomerOtpAsync(customer, booking, dayOffset: 52);
        var beforeComplete = await _api.RateBookingAsync(customer, booking.Id, 5);
        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        var unpaid = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);
        var beforePaid = await _api.RateBookingAsync(customer, booking.Id, 5);

        Assert.Equal(HttpStatusCode.BadRequest, beforeStart.StatusCode);
        Assert.Equal("You can rate a job after it is completed and paid.", await ReadMessageAsync(beforeStart));
        Assert.Equal(HttpStatusCode.BadRequest, beforeComplete.StatusCode);
        Assert.False(unpaid.CanRate);
        Assert.Equal(HttpStatusCode.BadRequest, beforePaid.StatusCode);
        Assert.Equal("You can rate a job after it is completed and paid.", await ReadMessageAsync(beforePaid));

        await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
    }

    [Fact]
    public async Task AnotherCustomerOrTheProvider_CannotRateSomeoneElsesJob()
    {
        var customer = await _api.RegisterCustomerAsync();
        var otherCustomer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 53);

        var otherCustomerAttempt = await _api.RateBookingAsync(otherCustomer, booking.Id, 1);
        var providerAttempt = await _api.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/rating",
            CoolAir,
            new RateBookingRequest(1, null));
        var stillUnrated = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal(HttpStatusCode.NotFound, otherCustomerAttempt.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, providerAttempt.StatusCode);
        Assert.True(stillUnrated.CanRate);
        Assert.Null(stillUnrated.CustomerRatingStars);
    }

    [Fact]
    public async Task RatingTheSameJobTwice_IsRejected()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 54);

        var first = await _api.RateBookingAsync(customer, booking.Id, 3);
        var second = await _api.RateBookingAsync(customer, booking.Id, 5);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal("This job has already been rated.", await ReadMessageAsync(second));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task StarsOutsideOneToFive_AreRejected(int stars)
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 55);

        var rated = await _api.RateBookingAsync(customer, booking.Id, stars);

        Assert.Equal(HttpStatusCode.BadRequest, rated.StatusCode);
        Assert.Equal("Choose a star rating from 1 to 5.", await ReadMessageAsync(rated));
    }

    [Fact]
    public async Task CommentLongerThanFiveHundredCharacters_IsRejected()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 56);

        var rated = await _api.RateBookingAsync(customer, booking.Id, 5, new string('a', BookingRating.CommentMaxLength + 1));

        Assert.Equal(HttpStatusCode.BadRequest, rated.StatusCode);
        Assert.Equal("Keep the comment to 500 characters or fewer.", await ReadMessageAsync(rated));
    }

    [Fact]
    public async Task LaterRatings_RecalculateTheProviderAverage()
    {
        var firstCustomer = await _api.RegisterCustomerAsync();
        var secondCustomer = await _api.RegisterCustomerAsync();
        var firstBooking = await CompleteAndPayAsync(firstCustomer, dayOffset: 57);
        var secondBooking = await CompleteAndPayAsync(secondCustomer, dayOffset: 58);

        var first = await _api.RateBookingAsync(firstCustomer, firstBooking.Id, 5);
        var second = await _api.RateBookingAsync(secondCustomer, secondBooking.Id, 3);
        var average = await GetCoolAirAverageAsync();

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(await ExpectedCoolAirAverageAsync(), average);
        Assert.True(average > 0);
    }

    [Fact]
    public async Task ALaterRequest_UsesTheUpdatedRatingInMatchReasons()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 59);
        await SetCoolAirAverageAsync(0m);

        var rated = await _api.RateBookingAsync(customer, booking.Id, 2);
        var ratedBooking = await rated.Content.ReadFromJsonAsync<BookingResponse>(JsonOptions);
        var expectedAverage = await ExpectedCoolAirAverageAsync();

        _api.PinClock(dayOffset: 60, hour: 7, minute: 0);
        var nextRequest = await _api.CreateRequestAsync(customer, "AC Not Cooling", dayOffset: 60, hour: 12);
        var nextOffer = await _api.GetOfferAsync(CoolAir, nextRequest.Id);
        var nextBooking = await _api.AcceptSuccessfullyAsync(CoolAir, nextOffer.OfferId);

        Assert.Equal(HttpStatusCode.OK, rated.StatusCode);
        Assert.Equal(2, ratedBooking?.CustomerRatingStars);
        Assert.Equal(expectedAverage, await GetCoolAirAverageAsync());
        Assert.DoesNotContain("New provider, no ratings yet", nextBooking.MatchReasons);
        Assert.Contains($"Rated {Math.Round(expectedAverage, 1):0.0} out of 5", nextBooking.MatchReasons);
    }

    [Fact]
    public async Task Customer_CannotRateACancelledJob()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await BookAsync(customer, dayOffset: 61);
        var cancelled = await _api.CancelBookingAsync(customer, booking.Id);
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        var rated = await _api.RateBookingAsync(customer, booking.Id, 5);
        var customerView = (await _api.GetCustomerBookingsAsync(customer)).Single(candidate => candidate.Id == booking.Id);

        Assert.Equal(HttpStatusCode.BadRequest, rated.StatusCode);
        Assert.Equal("You can rate a job after it is completed and paid.", await ReadMessageAsync(rated));
        Assert.Equal("Cancelled", customerView.Status);
        Assert.False(customerView.CanRate);
    }

    [Fact]
    public async Task RatingTheSameJobTwiceAtOnce_KeepsOneRating()
    {
        var customer = await _api.RegisterCustomerAsync();
        var booking = await CompleteAndPayAsync(customer, dayOffset: 62);

        var responses = await Task.WhenAll(
            _api.RateBookingAsync(customer, booking.Id, 4),
            _api.RateBookingAsync(customer, booking.Id, 2));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var rejected = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.BadRequest);
        Assert.Equal("This job has already been rated.", await ReadMessageAsync(rejected));
        Assert.Equal(await ExpectedCoolAirAverageAsync(), await GetCoolAirAverageAsync());
    }

    [Fact]
    public async Task RatingTwoJobsForTheSameProviderAtOnce_CountsBothInTheAverage()
    {
        var firstCustomer = await _api.RegisterCustomerAsync();
        var secondCustomer = await _api.RegisterCustomerAsync();
        var firstBooking = await CompleteAndPayAsync(firstCustomer, dayOffset: 63);
        var secondBooking = await CompleteAndPayAsync(secondCustomer, dayOffset: 64);

        var responses = await Task.WhenAll(
            _api.RateBookingAsync(firstCustomer, firstBooking.Id, 1),
            _api.RateBookingAsync(secondCustomer, secondBooking.Id, 5));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(await ExpectedCoolAirAverageAsync(), await GetCoolAirAverageAsync());
    }

    [Fact]
    public async Task ARatingSavedAfterAnotherRating_UsesTheLatestProviderAverage()
    {
        var firstCustomer = await _api.RegisterCustomerAsync();
        var secondCustomer = await _api.RegisterCustomerAsync();
        var firstBooking = await CompleteAndPayAsync(firstCustomer, dayOffset: 65);
        var secondBooking = await CompleteAndPayAsync(secondCustomer, dayOffset: 66);
        var existingStars = await ListCoolAirStarsAsync();
        var finalAverage = BookingRatingRules.AverageStars([.. existingStars, 1, 5]);
        await SetCoolAirAverageAsync(finalAverage);

        using var scope = _factory.Services.CreateScope();
        var bookingStore = scope.ServiceProvider.GetRequiredService<IBookingStore>();
        var staleBooking = await bookingStore.FindByIdAsync(secondBooking.Id, CancellationToken.None);
        Assert.NotNull(staleBooking);

        var first = await _api.RateBookingAsync(firstCustomer, firstBooking.Id, 1);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.NotEqual(finalAverage, await GetCoolAirAverageAsync());

        var ratingService = scope.ServiceProvider.GetRequiredService<IBookingRatingService>();
        await ratingService.RateCustomerBookingAsync(
            staleBooking.CustomerUserId,
            secondBooking.Id,
            new RateBookingRequest(5, null),
            CancellationToken.None);

        Assert.Equal(finalAverage, await GetCoolAirAverageAsync());
    }

    private async Task SetCoolAirAverageAsync(decimal averageRating)
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.ProviderProfiles
            .Where(profile => profile.BusinessName == "CoolAir Services")
            .ExecuteUpdateAsync(setters => setters.SetProperty(profile => profile.AverageRating, averageRating));
    }

    private async Task<BookingResponse> CompleteAndPayAsync(string customerEmail, int dayOffset)
    {
        var booking = await BookAsync(customerEmail, dayOffset);
        await StartWithCustomerOtpAsync(customerEmail, booking, dayOffset);
        await _api.UpdateBookingStatusAsync(CoolAir, booking.Id, "Completed");
        var paid = await _api.MarkBookingPaidAsync(CoolAir, booking.Id);
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        return booking;
    }

    private async Task<BookingResponse> BookAsync(string customerEmail, int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 7, minute: 0);
        var request = await _api.CreateRequestAsync(customerEmail, "AC Not Cooling", dayOffset, hour: 12);
        var offer = await _api.GetOfferAsync(CoolAir, request.Id);
        return await _api.AcceptSuccessfullyAsync(CoolAir, offer.OfferId);
    }

    private async Task StartWithCustomerOtpAsync(string customerEmail, BookingResponse booking, int dayOffset)
    {
        _api.PinClock(dayOffset, hour: 11, minute: 45);
        var customerBooking = (await _api.GetCustomerBookingsAsync(customerEmail))
            .Single(candidate => candidate.Id == booking.Id);
        Assert.False(string.IsNullOrEmpty(customerBooking.StartOtp));
        var started = await _api.StartBookingAsync(CoolAir, booking.Id, customerBooking.StartOtp!);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
    }

    private async Task<decimal> GetCoolAirAverageAsync()
    {
        var response = await _api.SendAsync(HttpMethod.Get, "/api/providers/me", CoolAir);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        return profile.AverageRating;
    }

    private async Task<decimal> ExpectedCoolAirAverageAsync() =>
        BookingRatingRules.AverageStars(await ListCoolAirStarsAsync());

    private async Task<List<int>> ListCoolAirStarsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await dbContext.BookingRatings
            .Where(rating => rating.ProviderProfile.BusinessName == "CoolAir Services")
            .Select(rating => rating.Stars)
            .ToListAsync();
    }
}
