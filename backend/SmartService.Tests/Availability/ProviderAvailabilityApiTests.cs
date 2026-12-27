using System.Net;
using System.Net.Http.Json;
using SmartService.Application.Availability.Dtos;
using SmartService.Tests.Auth;
using SmartService.Tests.Bookings;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Availability;

public sealed class ProviderAvailabilityApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly BookingApiClient _api;

    public ProviderAvailabilityApiTests(SmartServiceApiFactory factory)
    {
        _api = new BookingApiClient(factory);
    }

    [Fact]
    public async Task GetOwnAvailability_ReturnsTheSeededWeek_MondayFirst()
    {
        var availability = await GetAvailabilityAsync();

        Assert.Equal(7, availability.WorkingHours.Count);
        Assert.Equal("Monday", availability.WorkingHours[0].DayOfWeek);
        Assert.Equal("Sunday", availability.WorkingHours[^1].DayOfWeek);
        Assert.All(availability.WorkingHours, range => Assert.Equal(new TimeOnly(9, 0), range.StartTime));
    }

    [Fact]
    public async Task SaveOwnWorkingHours_ReplacesTheWeek_WithSplitShifts()
    {
        var response = await SaveHoursAsync(
            new WorkingHoursRange("Monday", new TimeOnly(9, 0), new TimeOnly(13, 0)),
            new WorkingHoursRange("Monday", new TimeOnly(15, 0), new TimeOnly(19, 0)),
            new WorkingHoursRange("Saturday", new TimeOnly(18, 0), TimeOnly.MinValue));
        var saved = await response.Content.ReadFromJsonAsync<ProviderAvailabilityResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(saved);
        Assert.Equal(3, saved.WorkingHours.Count);
        Assert.Equal(3, (await GetAvailabilityAsync()).WorkingHours.Count);

        await RestoreDefaultHoursAsync();
    }

    [Theory]
    [InlineData("Monday", 9, 13, "Monday", 12, 18, "cannot overlap")]
    [InlineData("Funday", 9, 13, "Monday", 14, 18, "not a day of the week")]
    [InlineData("Monday", 13, 9, "Tuesday", 9, 13, "must end after they start")]
    public async Task SaveOwnWorkingHours_RejectsInvalidRanges(
        string firstDay,
        int firstStart,
        int firstEnd,
        string secondDay,
        int secondStart,
        int secondEnd,
        string expectedMessage)
    {
        var response = await SaveHoursAsync(
            new WorkingHoursRange(firstDay, new TimeOnly(firstStart, 0), new TimeOnly(firstEnd, 0)),
            new WorkingHoursRange(secondDay, new TimeOnly(secondStart, 0), new TimeOnly(secondEnd, 0)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedMessage, await ReadMessageAsync(response));
    }

    [Fact]
    public async Task TimeOff_CanBeAddedListedAndRemoved()
    {
        var startsAt = PlatformDate(5).ToDateTime(new TimeOnly(9, 0));
        var add = await _api.SendAsync(
            HttpMethod.Post,
            "/api/providers/me/availability/time-off",
            CoolAir,
            new AddTimeOffRequest(startsAt, startsAt.AddDays(2), "Diwali"));
        var added = await add.Content.ReadFromJsonAsync<ProviderAvailabilityResponse>(JsonOptions);

        Assert.Equal(HttpStatusCode.OK, add.StatusCode);
        Assert.NotNull(added);
        var block = Assert.Single(added.TimeOff);
        Assert.Equal("Diwali", block.Reason);

        var remove = await _api.SendAsync(
            HttpMethod.Delete,
            $"/api/providers/me/availability/time-off/{block.Id}",
            CoolAir);
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);
        Assert.Empty((await GetAvailabilityAsync()).TimeOff);
    }

    [Fact]
    public async Task TimeOff_MustEndAfterItStarts_AndInTheFuture()
    {
        var startsAt = PlatformDate(5).ToDateTime(new TimeOnly(9, 0));
        var backwards = await _api.SendAsync(
            HttpMethod.Post,
            "/api/providers/me/availability/time-off",
            CoolAir,
            new AddTimeOffRequest(startsAt, startsAt.AddHours(-1), null));
        var past = await _api.SendAsync(
            HttpMethod.Post,
            "/api/providers/me/availability/time-off",
            CoolAir,
            new AddTimeOffRequest(startsAt.AddDays(-30), startsAt.AddDays(-29), null));

        Assert.Equal(HttpStatusCode.BadRequest, backwards.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, past.StatusCode);
    }

    [Theory]
    [InlineData("Z")]
    [InlineData("+05:30")]
    public async Task TimeOff_WithATimeZone_IsRejected(string zone)
    {
        var day = PlatformDate(6).ToString("yyyy-MM-dd");
        var response = await _api.SendAsync(
            HttpMethod.Post,
            "/api/providers/me/availability/time-off",
            CoolAir,
            new { startsAt = $"{day}T09:00:00{zone}", endsAt = $"{day}T12:00:00{zone}", reason = "Zoned" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("without a time zone", await ReadMessageAsync(response));
    }

    [Fact]
    public async Task RemovingSomeoneElsesTimeOff_ReturnsNotFound()
    {
        var response = await _api.SendAsync(HttpMethod.Delete, "/api/providers/me/availability/time-off/999999", CoolAir);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AvailabilityEndpoints_AreProviderOnly()
    {
        var customer = await _api.SendAsync(HttpMethod.Get, "/api/providers/me/availability", Customer);
        var anonymous = await _api.Http.GetAsync("/api/providers/me/availability");

        Assert.Equal(HttpStatusCode.Forbidden, customer.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private async Task<ProviderAvailabilityResponse> GetAvailabilityAsync()
    {
        var response = await _api.SendAsync(HttpMethod.Get, "/api/providers/me/availability", CoolAir);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProviderAvailabilityResponse>(JsonOptions))!;
    }

    private Task<HttpResponseMessage> SaveHoursAsync(params WorkingHoursRange[] ranges) =>
        _api.SendAsync(
            HttpMethod.Put,
            "/api/providers/me/availability/working-hours",
            CoolAir,
            new SaveWorkingHoursRequest(ranges));

    private async Task RestoreDefaultHoursAsync()
    {
        var response = await SaveHoursAsync(Enum.GetValues<DayOfWeek>()
            .Select(day => new WorkingHoursRange(day.ToString(), new TimeOnly(9, 0), new TimeOnly(19, 0)))
            .ToArray());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
