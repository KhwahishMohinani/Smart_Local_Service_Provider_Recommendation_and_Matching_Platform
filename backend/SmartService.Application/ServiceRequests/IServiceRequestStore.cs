using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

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

    /// <summary>
    /// Reads the stored status without touching tracked entities.
    /// </summary>
    Task<ServiceRequestStatus?> GetStatusAsync(int requestId, CancellationToken cancellationToken);

    /// <summary>
    /// Always writes the request row, failing with a concurrency conflict when someone else
    /// changed it after it was loaded.
    /// </summary>
    Task SaveChangeAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
