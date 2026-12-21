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
            serviceRequest.PreferredDate,
            serviceRequest.PreferredTime,
            serviceRequest.Budget,
            serviceRequest.Status.ToString(),
            serviceRequest.CreatedAtUtc);
    }
}
