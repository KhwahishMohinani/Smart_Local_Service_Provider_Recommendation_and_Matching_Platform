using SmartService.Application.ServiceRequests.Dtos;

namespace SmartService.Application.ServiceRequests;

public interface IServiceRequestService
{
    Task<IReadOnlyList<ServiceRequestResponse>> GetOwnRequestsAsync(
        string customerUserId,
        CancellationToken cancellationToken);

    Task<ServiceRequestResponse> GetOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken);

    Task<ServiceRequestResponse> CreateOwnRequestAsync(
        string customerUserId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken);

    Task<ServiceRequestResponse> UpdateOwnRequestAsync(
        string customerUserId,
        int requestId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken);

    Task<ServiceRequestResponse> CancelOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken);
}
