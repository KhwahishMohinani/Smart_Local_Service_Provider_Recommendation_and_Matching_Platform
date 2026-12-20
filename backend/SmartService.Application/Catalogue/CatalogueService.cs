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
        var name = RequireName(request.Name, "Category name is required.");
        if (await _catalogueStore.CategoryNameExistsAsync(name, cancellationToken))
        {
            throw new RequestValidationException("A category with this name already exists.");
        }

        var category = new ServiceCategory
        {
            Name = name,
            Description = NormalizeOptionalText(request.Description),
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
        var name = RequireName(request.Name, "Service name is required.");
        ValidateRateCard(request.CustomerPrice, request.KitDeduction);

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
            Description = NormalizeOptionalText(request.Description),
            CustomerPrice = request.CustomerPrice,
            KitDeduction = request.KitDeduction,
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
        var name = RequireName(request.Name, "Service name is required.");
        ValidateRateCard(request.CustomerPrice, request.KitDeduction);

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
        service.Description = NormalizeOptionalText(request.Description);
        service.CustomerPrice = request.CustomerPrice;
        service.KitDeduction = request.KitDeduction;

        await _catalogueStore.SaveChangesAsync(cancellationToken);
        return MapService(service);
    }

    public async Task DeleteServiceAsync(int serviceId, CancellationToken cancellationToken)
    {
        var service = await FindActiveServiceAsync(serviceId, cancellationToken);
        service.IsActive = false;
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
        var rateCard = RateCardCalculator.Calculate(service.CustomerPrice, service.KitDeduction);
        return new CatalogueServiceResponse(
            service.Id,
            service.Name,
            service.Description,
            service.CategoryId,
            service.Category.Name,
            service.IsActive,
            rateCard.CustomerPrice,
            rateCard.KitDeduction,
            rateCard.CommissionPercent,
            rateCard.CommissionAmount,
            rateCard.PartnerTakeHome);
    }

    private static void ValidateRateCard(decimal customerPrice, decimal kitDeduction)
    {
        if (customerPrice <= 0)
        {
            throw new RequestValidationException("Customer price must be greater than zero.");
        }

        if (kitDeduction < 0)
        {
            throw new RequestValidationException("Kit deduction cannot be negative.");
        }

        var rateCard = RateCardCalculator.Calculate(customerPrice, kitDeduction);
        if (rateCard.PartnerTakeHome <= 0)
        {
            throw new RequestValidationException("Partner take-home must be greater than zero after commission and kit deduction.");
        }
    }

    private static string RequireName(string? name, string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new RequestValidationException(errorMessage);
        }

        return name.Trim();
    }

    private static string NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }
}
