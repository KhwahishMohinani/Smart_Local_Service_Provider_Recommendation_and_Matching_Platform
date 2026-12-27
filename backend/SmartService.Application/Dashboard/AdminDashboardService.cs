using SmartService.Application.Catalogue;
using SmartService.Application.Common.Time;
using SmartService.Application.Dashboard.Dtos;
using SmartService.Domain.Enums;

namespace SmartService.Application.Dashboard;

public sealed class AdminDashboardService : IAdminDashboardService
{
    public const int TopServiceLimit = 5;
    public const int PendingProviderLimit = 5;

    private readonly IAdminDashboardStore _dashboardStore;
    private readonly IPlatformClock _clock;

    public AdminDashboardService(IAdminDashboardStore dashboardStore, IPlatformClock clock)
    {
        _dashboardStore = dashboardStore;
        _clock = clock;
    }

    public async Task<AdminDashboardResponse> GetDashboardAsync(string? month, CancellationToken cancellationToken)
    {
        var selectedMonth = DashboardMonth.Parse(month, _clock.LocalNow);

        var totalCustomers = await _dashboardStore.CountCustomersAsync(cancellationToken);
        var newCustomers = await _dashboardStore.CountCustomersCreatedBetweenAsync(
            _clock.ToUtc(selectedMonth.StartsAt),
            _clock.ToUtc(selectedMonth.EndsAt),
            cancellationToken);
        var providersByStatus = await _dashboardStore.CountProvidersByStatusAsync(cancellationToken);
        var pendingRevisions = await _dashboardStore.CountPendingRevisionsAsync(cancellationToken);
        var pendingProviders = await _dashboardStore.ListPendingProvidersAsync(PendingProviderLimit, cancellationToken);
        var totalBookings = await _dashboardStore.CountNonCancelledBookingsAsync(cancellationToken);
        var unpaidJobs = await _dashboardStore.CountUnpaidCompletedBookingsAsync(cancellationToken);
        var monthBookings = await _dashboardStore.ListNonCancelledBookingsBetweenAsync(
            selectedMonth.StartsAt,
            selectedMonth.EndsAt,
            cancellationToken);

        return new AdminDashboardResponse(
            selectedMonth.ToString(),
            totalCustomers,
            newCustomers,
            providersByStatus.Values.Sum(),
            providersByStatus.GetValueOrDefault(VerificationStatus.Verified),
            totalBookings,
            providersByStatus.GetValueOrDefault(VerificationStatus.PendingVerification) + pendingRevisions,
            BuildDailyActivity(selectedMonth, monthBookings),
            SumCompletedValue(monthBookings),
            RateCardCalculator.CommissionPercent,
            SumCommission(monthBookings),
            RankTopServices(monthBookings),
            pendingProviders,
            unpaidJobs);
    }

    private static DailyBookingActivityResponse[] BuildDailyActivity(
        DashboardMonth month,
        IReadOnlyList<DashboardBooking> bookings)
    {
        var bookingsByDay = bookings.ToLookup(booking => DateOnly.FromDateTime(booking.SlotStart));
        return month.Days
            .Select(day =>
            {
                var dayBookings = bookingsByDay[day].ToArray();
                return new DailyBookingActivityResponse(day, dayBookings.Length, SumCompletedValue(dayBookings));
            })
            .ToArray();
    }

    private static TopServiceResponse[] RankTopServices(IReadOnlyList<DashboardBooking> bookings)
    {
        return bookings
            .GroupBy(booking => booking.ServiceId)
            .Select(group =>
            {
                var service = group.First();
                return new TopServiceResponse(service.ServiceId, service.ServiceName, service.CategoryName, group.Count());
            })
            .OrderByDescending(service => service.BookingCount)
            .ThenBy(service => service.ServiceName, StringComparer.OrdinalIgnoreCase)
            .Take(TopServiceLimit)
            .ToArray();
    }

    private static decimal SumCompletedValue(IEnumerable<DashboardBooking> bookings) =>
        Completed(bookings).Sum(booking => booking.Price);

    private static decimal SumCommission(IEnumerable<DashboardBooking> bookings) =>
        Completed(bookings).Sum(booking => RateCardCalculator.Calculate(booking.Price).CommissionAmount);

    private static IEnumerable<DashboardBooking> Completed(IEnumerable<DashboardBooking> bookings) =>
        bookings.Where(booking => booking.Status == BookingStatus.Completed);
}
