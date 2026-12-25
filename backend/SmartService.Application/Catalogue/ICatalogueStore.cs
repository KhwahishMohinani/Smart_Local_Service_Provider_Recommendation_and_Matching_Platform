using SmartService.Domain.Entities;

namespace SmartService.Application.Catalogue;

public interface ICatalogueStore
{
    Task<IReadOnlyList<ServiceCategory>> GetCategoriesAsync(bool activeOnly, CancellationToken cancellationToken);

    Task<IReadOnlyList<Service>> GetServicesAsync(bool activeOnly, CancellationToken cancellationToken);

    Task<ServiceCategory?> FindCategoryByIdAsync(int categoryId, CancellationToken cancellationToken);

    Task<Service?> FindServiceByIdAsync(int serviceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProviderService>> GetActiveOffersOfServiceAsync(
        int serviceId,
        CancellationToken cancellationToken);

    Task<bool> CategoryNameExistsAsync(string name, CancellationToken cancellationToken);

    Task<bool> ServiceNameExistsAsync(
        int categoryId,
        string name,
        CancellationToken cancellationToken,
        int? excludingServiceId = null);

    Task AddCategoryAsync(ServiceCategory category, CancellationToken cancellationToken);

    Task AddServiceAsync(Service service, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
