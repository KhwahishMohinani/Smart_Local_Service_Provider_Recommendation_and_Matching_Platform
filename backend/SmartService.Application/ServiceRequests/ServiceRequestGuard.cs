using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.ServiceRequests;

/// <summary>Checks shared by every feature that acts on a customer's own service request.</summary>
public static class ServiceRequestGuard
{
    public static void EnsureCustomerIsIdentified(string customerUserId)
    {
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            throw new ForbiddenAccessException("The current customer could not be identified.");
        }
    }

    public static async Task<ServiceRequest> GetRequiredOwnRequestAsync(
        this IServiceRequestStore serviceRequestStore,
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        EnsureCustomerIsIdentified(customerUserId);

        return await serviceRequestStore.FindByIdForCustomerAsync(requestId, customerUserId, cancellationToken)
            ?? throw new ResourceNotFoundException("The service request was not found.");
    }

    public static void EnsureRequestIsOpen(ServiceRequest serviceRequest, string message)
    {
        if (serviceRequest.Status != ServiceRequestStatus.Open)
        {
            throw new RequestValidationException(message);
        }
    }

    /// <summary>Catalogue services and categories are soft-deleted, so an inactive one counts as removed.</summary>
    public static void EnsureServiceIsAvailable(Service service)
    {
        if (!service.IsActive || !service.Category.IsActive)
        {
            throw new RequestValidationException("The selected service is not available.");
        }
    }
}
