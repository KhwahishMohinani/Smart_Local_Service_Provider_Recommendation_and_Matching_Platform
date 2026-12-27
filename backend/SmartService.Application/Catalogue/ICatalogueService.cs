using SmartService.Application.Catalogue.Dtos;

namespace SmartService.Application.Catalogue;

public interface ICatalogueService
{
    Task<IReadOnlyList<ServiceCategoryResponse>> GetCategoriesAsync(
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogueServiceResponse>> GetServicesAsync(
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<ServiceCategoryResponse> CreateCategoryAsync(
        CreateServiceCategoryRequest request,
        CancellationToken cancellationToken);

    Task<CatalogueServiceResponse> CreateServiceAsync(
        CreateCatalogueServiceRequest request,
        CancellationToken cancellationToken);

    Task<CatalogueServiceResponse> UpdateServiceAsync(
        int serviceId,
        UpdateCatalogueServiceRequest request,
        CancellationToken cancellationToken);

    Task DeleteServiceAsync(int serviceId, CancellationToken cancellationToken);
}
