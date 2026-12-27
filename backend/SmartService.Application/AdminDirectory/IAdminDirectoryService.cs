using SmartService.Application.AdminDirectory.Dtos;

namespace SmartService.Application.AdminDirectory;

public interface IAdminDirectoryService
{
    Task<PagedResponse<AdminCustomerResponse>> ListCustomersAsync(
        AdminCustomerQuery query,
        CancellationToken cancellationToken);

    Task<PagedResponse<AdminServiceRequestResponse>> ListServiceRequestsAsync(
        AdminServiceRequestQuery query,
        CancellationToken cancellationToken);

    Task<AdminServiceRequestDetailResponse> GetServiceRequestAsync(int requestId, CancellationToken cancellationToken);

    Task<PagedResponse<AdminBookingResponse>> ListBookingsAsync(
        AdminBookingQuery query,
        CancellationToken cancellationToken);
}
