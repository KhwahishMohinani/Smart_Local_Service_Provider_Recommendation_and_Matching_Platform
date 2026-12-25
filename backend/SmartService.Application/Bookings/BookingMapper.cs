using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;

namespace SmartService.Application.Bookings;

internal static class BookingMapper
{
    public static async Task<BookingResponse> LoadResponseAsync(
        IBookingStore bookingStore,
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await bookingStore.FindByIdAsync(bookingId, cancellationToken)
            ?? throw new ResourceNotFoundException("The booking was not found.");
        return (await ToResponsesAsync(bookingStore, [booking], cancellationToken))[0];
    }

    public static async Task<IReadOnlyList<BookingResponse>> ToResponsesAsync(
        IBookingStore bookingStore,
        IReadOnlyList<Booking> bookings,
        CancellationToken cancellationToken)
    {
        var userIds = bookings
            .Select(booking => booking.CustomerUserId)
            .Concat(bookings.SelectMany(booking => booking.StatusChanges.Select(change => change.ChangedByUserId)))
            .Distinct()
            .ToArray();
        var userNames = await bookingStore.GetUserNamesAsync(userIds, cancellationToken);
        return bookings.Select(booking => ToResponse(booking, userNames)).ToArray();
    }

    public static BookingResponse ToResponse(Booking booking, IReadOnlyDictionary<string, string> userNames)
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
            booking.Status.ToString(),
            booking.ProviderProfileId,
            booking.ProviderProfile.BusinessName,
            customerName,
            booking.MatchScore,
            SplitReasons(booking.MatchReasons),
            booking.CreatedAtUtc,
            booking.UpdatedAtUtc,
            history);
    }

    public static IReadOnlyList<string> SplitReasons(string reasons) =>
        reasons.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static string JoinReasons(IEnumerable<string> reasons) => string.Join('\n', reasons);

    private static string DescribeActor(Booking booking, string userId, IReadOnlyDictionary<string, string> userNames)
    {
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
