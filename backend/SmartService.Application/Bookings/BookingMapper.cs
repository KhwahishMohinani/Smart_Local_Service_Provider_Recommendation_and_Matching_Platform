using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Catalogue;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

internal static class BookingMapper
{
    public static async Task<BookingResponse> LoadResponseAsync(
        IBookingStore bookingStore,
        IPlatformClock clock,
        int bookingId,
        bool isCustomerView,
        CancellationToken cancellationToken)
    {
        var booking = await bookingStore.FindByIdAsync(bookingId, cancellationToken)
            ?? throw new ResourceNotFoundException("The booking was not found.");
        return (await ToResponsesAsync(bookingStore, clock, [booking], isCustomerView, cancellationToken))[0];
    }

    public static async Task<IReadOnlyList<BookingResponse>> ToResponsesAsync(
        IBookingStore bookingStore,
        IPlatformClock clock,
        IReadOnlyList<Booking> bookings,
        bool isCustomerView,
        CancellationToken cancellationToken)
    {
        var userIds = bookings
            .Select(booking => booking.CustomerUserId)
            .Concat(bookings.SelectMany(booking => booking.StatusChanges.Select(change => change.ChangedByUserId)))
            .Distinct()
            .ToArray();
        var userNames = await bookingStore.GetUserNamesAsync(userIds, cancellationToken);
        return bookings.Select(booking => ToResponse(booking, userNames, clock, isCustomerView)).ToArray();
    }

    public static BookingResponse ToResponse(
        Booking booking,
        IReadOnlyDictionary<string, string> userNames,
        IPlatformClock clock,
        bool isCustomerView)
    {
        var customerName = userNames.GetValueOrDefault(booking.CustomerUserId, string.Empty);
        var history = booking.StatusChanges
            .OrderBy(change => change.ChangedAtUtc)
            .ThenBy(change => change.Id)
            .Select(change => new BookingStatusChangeResponse(
                change.FromStatus?.ToString(),
                change.ToStatus.ToString(),
                DescribeActor(booking, change.ChangedByUserId, userNames),
                change.ChangedAtUtc))
            .ToArray();

        var windowOpen = booking.Status == BookingStatus.Accepted
            && BookingStartRules.IsWindowOpen(clock.LocalNow, booking.SlotStart, booking.SlotEnd);
        var startOtp = isCustomerView && windowOpen ? booking.StartOtp : null;

        return new BookingResponse(
            booking.Id,
            booking.ServiceRequestId,
            booking.Service.Name,
            booking.Service.Category.Name,
            booking.ServiceRequest.Description,
            booking.ServiceRequest.Address,
            booking.SlotStart,
            booking.SlotEnd,
            booking.Price,
            isCustomerView ? null : RateCardCalculator.Calculate(booking.Price).PartnerTakeHome,
            booking.Status.ToString(),
            booking.ProviderProfileId,
            booking.ProviderProfile.BusinessName,
            customerName,
            booking.MatchScore,
            SplitReasons(booking.MatchReasons),
            booking.CreatedAtUtc,
            booking.UpdatedAtUtc,
            BookingStartRules.WindowOpensAt(booking.SlotStart),
            BookingStartRules.WindowClosesAt(booking.SlotEnd),
            windowOpen,
            HasStartWindowClosed(booking, clock),
            windowOpen && booking.StartOtpFailedAttempts >= BookingStartRules.MaxFailedAttempts,
            startOtp,
            booking.StartedAtUtc,
            DescribePaymentStatus(booking),
            booking.PaidAtUtc is { } paidAtUtc ? DateTime.SpecifyKind(paidAtUtc, DateTimeKind.Utc) : null,
            booking.Rating?.Stars,
            booking.Rating?.Comment,
            isCustomerView && BookingRatingRules.CanCustomerRate(booking),
            history);
    }

    public static IReadOnlyList<string> SplitReasons(string reasons) =>
        reasons.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static string JoinReasons(IEnumerable<string> reasons) => string.Join('\n', reasons);

    public static string? DescribePaymentStatus(Booking booking)
    {
        if (booking.Status != BookingStatus.Completed)
        {
            return null;
        }

        return (BookingPaymentRules.IsUnpaid(booking) ? BookingPaymentStatus.Unpaid : BookingPaymentStatus.Paid)
            .ToString();
    }

    private static bool HasStartWindowClosed(Booking booking, IPlatformClock clock) => booking.Status switch
    {
        BookingStatus.Accepted => booking.StartedAtUtc is null
            && BookingStartRules.HasWindowClosed(clock.LocalNow, booking.SlotEnd),
        BookingStatus.Cancelled => BookingStartRules.WasMissedStart(booking),
        _ => false
    };

    private static string DescribeActor(Booking booking, string userId, IReadOnlyDictionary<string, string> userNames)
    {
        if (userId == BookingActors.SystemUserId)
        {
            return "System";
        }

        if (userId == booking.CustomerUserId)
        {
            return "Customer";
        }

        if (userId == booking.ProviderProfile.UserId)
        {
            return "Provider";
        }

        return userNames.GetValueOrDefault(userId, "System");
    }
}
