using SmartService.Application.Catalogue.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Entities;

namespace SmartService.Application.Catalogue;

public sealed class CatalogueService : ICatalogueService
{
    private readonly ICatalogueStore _catalogueStore;

    public CatalogueService(ICatalogueStore catalogueStore)
    {
        _catalogueStore = catalogueStore;
    }

    public async Task<IReadOnlyList<ServiceCategoryResponse>> GetCategoriesAsync(
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var categories = await _catalogueStore.GetCategoriesAsync(!includeInactive, cancellationToken);
        return categories.Select(MapCategory).ToArray();
    }

    public async Task<IReadOnlyList<CatalogueServiceResponse>> GetServicesAsync(
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var services = await _catalogueStore.GetServicesAsync(!includeInactive, cancellationToken);
        return services.Select(MapService).ToArray();
    }

    public async Task<ServiceCategoryResponse> CreateCategoryAsync(
        CreateServiceCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var name = RequireName(request.Name, "Category name", ServiceCategory.NameMaxLength);
        var description = NormalizeDescription(request.Description, ServiceCategory.DescriptionMaxLength);
        if (await _catalogueStore.CategoryNameExistsAsync(name, cancellationToken))
        {
            throw new RequestValidationException("A category with this name already exists.");
        }

        var category = new ServiceCategory
        {
            Name = name,
            Description = description,
            IsActive = true
        };

        await _catalogueStore.AddCategoryAsync(category, cancellationToken);
        await _catalogueStore.SaveChangesAsync(cancellationToken);
        return MapCategory(category);
    }

    public async Task<CatalogueServiceResponse> CreateServiceAsync(
        CreateCatalogueServiceRequest request,
        CancellationToken cancellationToken)
    {
        var name = RequireName(request.Name, "Service name", Service.NameMaxLength);
        var description = NormalizeDescription(request.Description, Service.DescriptionMaxLength);
        ValidateRateCard(request.CustomerPrice);

        var category = await _catalogueStore.FindCategoryByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new ResourceNotFoundException("The selected category was not found.");

        if (!category.IsActive)
        {
            throw new RequestValidationException("Services can only be added to an active category.");
        }

        if (await _catalogueStore.ServiceNameExistsAsync(category.Id, name, cancellationToken))
        {
            throw new RequestValidationException("This category already has a service with that name.");
        }

        var service = new Service
        {
            CategoryId = category.Id,
            Name = name,
            Description = description,
            CustomerPrice = request.CustomerPrice,
            IsActive = true,
            Category = category
        };

        await _catalogueStore.AddServiceAsync(service, cancellationToken);
        await _catalogueStore.SaveChangesAsync(cancellationToken);
        return MapService(service);
    }

    public async Task<CatalogueServiceResponse> UpdateServiceAsync(
        int serviceId,
        UpdateCatalogueServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await FindActiveServiceAsync(serviceId, cancellationToken);
        var name = RequireName(request.Name, "Service name", Service.NameMaxLength);
        var description = NormalizeDescription(request.Description, Service.DescriptionMaxLength);
        ValidateRateCard(request.CustomerPrice);

        var category = await _catalogueStore.FindCategoryByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new ResourceNotFoundException("The selected category was not found.");

        if (!category.IsActive)
        {
            throw new RequestValidationException("Services can only belong to an active category.");
        }

        if (await _catalogueStore.ServiceNameExistsAsync(category.Id, name, cancellationToken, service.Id))
        {
            throw new RequestValidationException("This category already has a service with that name.");
        }

        service.CategoryId = category.Id;
        service.Category = category;
        service.Name = name;
        service.Description = description;
        service.CustomerPrice = request.CustomerPrice;

        await _catalogueStore.SaveChangesAsync(cancellationToken);
        return MapService(service);
    }

    public async Task DeleteServiceAsync(int serviceId, CancellationToken cancellationToken)
    {
        var service = await FindActiveServiceAsync(serviceId, cancellationToken);
        service.IsActive = false;

        var activeOffers = await _catalogueStore.GetActiveOffersOfServiceAsync(service.Id, cancellationToken);
        foreach (var offeredService in activeOffers)
        {
            offeredService.IsActive = false;
        }

        await _catalogueStore.SaveChangesAsync(cancellationToken);
    }

    private async Task<Service> FindActiveServiceAsync(int serviceId, CancellationToken cancellationToken)
    {
        var service = await _catalogueStore.FindServiceByIdAsync(serviceId, cancellationToken);
        if (service is null || !service.IsActive)
        {
            throw new ResourceNotFoundException("The service was not found.");
        }

        return service;
    }

    private static ServiceCategoryResponse MapCategory(ServiceCategory category)
    {
        return new ServiceCategoryResponse(category.Id, category.Name, category.Description, category.IsActive);
    }

    private static CatalogueServiceResponse MapService(Service service)
    {
        var rateCard = RateCardCalculator.Calculate(service.CustomerPrice);
        return new CatalogueServiceResponse(
            service.Id,
            service.Name,
            service.Description,
            service.CategoryId,
            service.Category.Name,
            service.IsActive,
            rateCard.CustomerPrice,
            rateCard.CommissionPercent,
            rateCard.CommissionAmount,
            rateCard.PartnerTakeHome);
    }

    private static void ValidateRateCard(decimal customerPrice)
    {
        if (customerPrice <= 0)
        {
            throw new RequestValidationException("Customer price must be greater than zero.");
        }

        var rateCard = RateCardCalculator.Calculate(customerPrice);
        if (rateCard.PartnerTakeHome <= 0)
        {
            throw new RequestValidationException("Partner take-home must be greater than zero after commission.");
        }
    }

    private static string RequireName(string? name, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new RequestValidationException($"{fieldName} is required.");
        }

        return EnsureMaxLength(name.Trim(), fieldName, maxLength);
    }

    private static string NormalizeDescription(string? value, int maxLength)
    {
        var description = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        return EnsureMaxLength(description, "Description", maxLength);
    }

    private static string EnsureMaxLength(string value, string fieldName, int maxLength)
    {
        if (value.Length > maxLength)
        {
            throw new RequestValidationException($"{fieldName} must be {maxLength} characters or fewer.");
        }

        return value;
    }
}
