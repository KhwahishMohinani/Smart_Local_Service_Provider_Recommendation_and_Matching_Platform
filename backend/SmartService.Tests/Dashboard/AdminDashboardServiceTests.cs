using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.Dashboard;
using SmartService.Application.Dashboard.Dtos;
using SmartService.Domain.Enums;
using SmartService.Tests.Common;

namespace SmartService.Tests.Dashboard;

public sealed class AdminDashboardServiceTests
{
    private readonly FakeAdminDashboardStore _store = new();
    private readonly AdminDashboardService _service;

    public AdminDashboardServiceTests()
    {
        var timeProvider = new ManualTimeProvider();
        timeProvider.Set(new DateTimeOffset(2027, 1, 31, 20, 0, 0, TimeSpan.Zero));
        var clock = new PlatformClock(timeProvider, TimeZoneInfo.FindSystemTimeZoneById(PlatformClock.DefaultTimeZoneId));
        _service = new AdminDashboardService(_store, clock);
    }

    [Fact]
    public async Task GetDashboardAsync_DefaultsToTheCurrentPlatformMonth()
    {
        var dashboard = await _service.GetDashboardAsync(null, CancellationToken.None);

        Assert.Equal("2027-02", dashboard.Month);
        Assert.Equal(28, dashboard.DailyActivity.Count);
        Assert.Equal(new DateOnly(2027, 2, 1), dashboard.DailyActivity[0].Date);
        Assert.Equal(new DateOnly(2027, 2, 28), dashboard.DailyActivity[^1].Date);
    }

    [Fact]
    public async Task GetDashboardAsync_CountsNewCustomersWithinThePlatformMonth()
    {
        await _service.GetDashboardAsync("2027-03", CancellationToken.None);

        Assert.Equal(new DateTime(2027, 2, 28, 18, 30, 0), _store.CustomerWindow.FromUtc);
        Assert.Equal(new DateTime(2027, 3, 31, 18, 30, 0), _store.CustomerWindow.UntilUtc);
    }

    [Theory]
    [InlineData("2027-13")]
    [InlineData("2027-1")]
    [InlineData("January")]
    [InlineData("2027-01-15")]
    [InlineData("1999-12")]
    [InlineData("9999-12")]
    public async Task GetDashboardAsync_RejectsAnInvalidMonth(string month)
    {
        await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.GetDashboardAsync(month, CancellationToken.None));
    }

    [Fact]
    public async Task GetDashboardAsync_GroupsBookingsByDay_AndValuesOnlyCompletedJobs()
    {
        _store.Bookings.Add(CreateBooking(1, day: 5, price: 1000m, BookingStatus.Completed));
        _store.Bookings.Add(CreateBooking(1, day: 5, price: 500m, BookingStatus.Accepted));
        _store.Bookings.Add(CreateBooking(2, day: 9, price: 250m, BookingStatus.Completed));

        var dashboard = await _service.GetDashboardAsync("2027-02", CancellationToken.None);

        Assert.Equal(new DailyBookingActivityResponse(new DateOnly(2027, 2, 5), 2, 1000m), dashboard.DailyActivity[4]);
        Assert.Equal(new DailyBookingActivityResponse(new DateOnly(2027, 2, 6), 0, 0m), dashboard.DailyActivity[5]);
        Assert.Equal(1250m, dashboard.BookingValue);
        Assert.Equal(20m, dashboard.CommissionPercent);
        Assert.Equal(250m, dashboard.CommissionAmount);
    }

    [Fact]
    public async Task GetDashboardAsync_ReturnsTheFiveMostBookedServices()
    {
        for (var serviceId = 1; serviceId <= 6; serviceId++)
        {
            for (var count = 0; count < serviceId; count++)
            {
                _store.Bookings.Add(CreateBooking(serviceId, day: 3, price: 100m, BookingStatus.Accepted));
            }
        }

        var dashboard = await _service.GetDashboardAsync("2027-02", CancellationToken.None);

        Assert.Equal([6, 5, 4, 3, 2], dashboard.TopServices.Select(service => service.ServiceId).ToArray());
        Assert.Equal(6, dashboard.TopServices[0].BookingCount);
    }

    [Fact]
    public async Task GetDashboardAsync_SummarisesProviderVerification()
    {
        _store.ProvidersByStatus[VerificationStatus.Verified] = 4;
        _store.ProvidersByStatus[VerificationStatus.PendingVerification] = 2;
        _store.ProvidersByStatus[VerificationStatus.Draft] = 1;

        var dashboard = await _service.GetDashboardAsync("2027-02", CancellationToken.None);

        Assert.Equal(7, dashboard.TotalProviders);
        Assert.Equal(4, dashboard.VerifiedProviders);
        Assert.Equal(2, dashboard.PendingVerifications);
    }

    private static DashboardBooking CreateBooking(int serviceId, int day, decimal price, BookingStatus status) =>
        new(serviceId, $"Service {serviceId}", "Category", new DateTime(2027, 2, day, 10, 0, 0), price, status);

    private sealed class FakeAdminDashboardStore : IAdminDashboardStore
    {
        public List<DashboardBooking> Bookings { get; } = [];

        public Dictionary<VerificationStatus, int> ProvidersByStatus { get; } = [];

        public (DateTime FromUtc, DateTime UntilUtc) CustomerWindow { get; private set; }

        public Task<int> CountCustomersAsync(CancellationToken cancellationToken) => Task.FromResult(0);

        public Task<int> CountCustomersCreatedBetweenAsync(
            DateTime fromUtc,
            DateTime untilUtc,
            CancellationToken cancellationToken)
        {
            CustomerWindow = (fromUtc, untilUtc);
            return Task.FromResult(0);
        }

        public Task<IReadOnlyDictionary<VerificationStatus, int>> CountProvidersByStatusAsync(
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<VerificationStatus, int>>(ProvidersByStatus);

        public Task<int> CountPendingRevisionsAsync(CancellationToken cancellationToken) => Task.FromResult(0);

        public Task<IReadOnlyList<PendingProviderResponse>> ListPendingProvidersAsync(
            int limit,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PendingProviderResponse>>([]);

        public Task<int> CountNonCancelledBookingsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Bookings.Count);

        public Task<int> CountUnpaidCompletedBookingsAsync(CancellationToken cancellationToken) => Task.FromResult(0);

        public Task<IReadOnlyList<DashboardBooking>> ListNonCancelledBookingsBetweenAsync(
            DateTime fromLocal,
            DateTime untilLocal,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DashboardBooking>>(
                Bookings.Where(booking => booking.SlotStart >= fromLocal && booking.SlotStart < untilLocal).ToArray());
    }
}
