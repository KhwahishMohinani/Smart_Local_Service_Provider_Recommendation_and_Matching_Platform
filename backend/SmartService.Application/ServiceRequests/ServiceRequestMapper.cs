using SmartService.Application.Addresses;
using SmartService.Application.Bookings;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Entities;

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
            PostalAddressRules.ToResponse(serviceRequest),
            serviceRequest.PreferredDate,
            serviceRequest.PreferredTime,
            serviceRequest.Status.ToString(),
            serviceRequest.CreatedAtUtc,
            ToMatchedProvider(serviceRequest));
    }

    private static MatchedProviderResponse? ToMatchedProvider(ServiceRequest serviceRequest)
    {
        var booking = MatchedBookingRules.Find(serviceRequest);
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
