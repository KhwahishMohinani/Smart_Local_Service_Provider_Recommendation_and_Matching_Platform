using System.Linq.Expressions;
using SmartService.Application.Bookings;
using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.ServiceRequests;

public static class MatchedBookingRules
{
    /// <summary>
    /// The booking whose provider is shown for a request: the latest live booking of a booked request,
    /// or the missed start that expired it.
    /// </summary>
    public static Expression<Func<ServiceRequest, Booking?>> Select { get; } =
        ExpressionInlining.Expand<ServiceRequest, Booking?>(request =>
            request.Bookings
                .Where(booking =>
                    (request.Status == ServiceRequestStatus.Booked && booking.Status != BookingStatus.Cancelled)
                    || (request.Status == ServiceRequestStatus.Expired
                        && ExpressionInlining.Apply(BookingStartRules.IsMissedStart, booking)))
                .OrderByDescending(booking => booking.CreatedAtUtc)
                .FirstOrDefault());

    private static readonly Func<ServiceRequest, Booking?> SelectCompiled = Select.Compile();

    public static Booking? Find(ServiceRequest request) => SelectCompiled(request);
}
