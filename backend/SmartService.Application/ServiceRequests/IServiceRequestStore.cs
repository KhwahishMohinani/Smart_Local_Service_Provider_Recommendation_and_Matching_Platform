using SmartService.Domain.Entities;

namespace SmartService.Application.ServiceRequests;

public interface IServiceRequestStore
{
    Task<IReadOnlyList<ServiceRequest>> ListByCustomerAsync(
        string customerUserId,
        CancellationToken cancellationToken);

    Task<ServiceRequest?> FindByIdForCustomerAsync(
        int requestId,
        string customerUserId,
        CancellationToken cancellationToken);

    Task AddAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
