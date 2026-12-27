using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public enum BookingActor
{
    Customer,
    Provider,
    System
}

public static class BookingActors
{
    public const string SystemUserId = "system";
}

public static class BookingStateMachine
{
    public static bool CanChange(BookingStatus from, BookingStatus to, BookingActor actor)
    {
        return (from, to, actor) switch
        {
            (BookingStatus.Accepted, BookingStatus.InProgress, BookingActor.Provider) => true,
            (BookingStatus.Accepted, BookingStatus.Cancelled, BookingActor.Customer) => true,
            (BookingStatus.Accepted, BookingStatus.Cancelled, BookingActor.Provider) => true,
            (BookingStatus.Accepted, BookingStatus.Cancelled, BookingActor.System) => true,
            (BookingStatus.InProgress, BookingStatus.Completed, BookingActor.Provider) => true,
            _ => false
        };
    }

    /// <summary>
    /// A list rather than only a method, so database queries can filter on it.
    /// </summary>
    public static IReadOnlyCollection<BookingStatus> ActiveStatuses { get; } =
        [BookingStatus.Accepted, BookingStatus.InProgress];

    public static bool IsActive(BookingStatus status) => ActiveStatuses.Contains(status);
}
