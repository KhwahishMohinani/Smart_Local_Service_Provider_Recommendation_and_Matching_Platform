using SmartService.Application.Bookings;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.ServiceRequests;

internal static class ServiceRequestMapper
{
    public static ServiceRequestResponse ToResponse(ServiceRequest serviceRequest)
    {
        return new ServiceRequestResponse(
            serviceRequest.Id,
            serviceRequest.ServiceId,
            serviceRequest.Service.Name,
            serviceRequest.Service.CategoryId,
            serviceRequest.Service.Category.Name,
            serviceRequest.Service.CustomerPrice,
            serviceRequest.Description,
            serviceRequest.Address,
            serviceRequest.PreferredDate,
            serviceRequest.PreferredTime,
            serviceRequest.Status.ToString(),
            serviceRequest.CreatedAtUtc,
            ToMatchedProvider(serviceRequest));
    }

    public static Booking? FindMatchedBooking(ServiceRequest serviceRequest)
    {
        if (serviceRequest.Status is not (ServiceRequestStatus.Booked or ServiceRequestStatus.Expired))
        {
            return null;
        }

        return serviceRequest.Bookings
            .Where(candidate => serviceRequest.Status == ServiceRequestStatus.Booked
                ? candidate.Status != BookingStatus.Cancelled
                : BookingStartRules.WasMissedStart(candidate))
            .OrderByDescending(candidate => candidate.CreatedAtUtc)
            .FirstOrDefault();
    }

    private static MatchedProviderResponse? ToMatchedProvider(ServiceRequest serviceRequest)
    {
        var booking = FindMatchedBooking(serviceRequest);
        if (booking is null)
        {
            return null;
        }

        return new MatchedProviderResponse(
            booking.Id,
            booking.ProviderProfile.BusinessName,
            booking.Status.ToString(),
            BookingMapper.DescribePaymentStatus(booking),
            booking.Rating?.Stars,
            booking.Rating?.Comment,
            BookingRatingRules.CanCustomerRate(booking),
            booking.MatchScore,
            BookingMapper.SplitReasons(booking.MatchReasons));
    }
}
