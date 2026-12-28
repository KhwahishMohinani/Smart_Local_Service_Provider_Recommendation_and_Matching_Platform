using SmartService.Application.AdminDirectory.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.AdminDirectory;

public interface IAdminDirectoryStore
{
    Task<PageResult<AdminCustomerResponse>> ListCustomersAsync(
        AdminCustomerFilter filter,
        CancellationToken cancellationToken);

    Task<PageResult<ServiceRequest>> ListServiceRequestsAsync(
        AdminServiceFilter<ServiceRequestStatus> filter,
        CancellationToken cancellationToken);

    Task<ServiceRequest?> FindServiceRequestAsync(int requestId, CancellationToken cancellationToken);

    Task<PageResult<Booking>> ListBookingsAsync(
        AdminBookingFilter filter,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken);
}
