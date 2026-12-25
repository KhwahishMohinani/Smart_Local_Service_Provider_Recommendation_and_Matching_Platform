using Microsoft.EntityFrameworkCore;
using SmartService.Application.Catalogue;
using SmartService.Domain.Entities;

namespace SmartService.Infrastructure.Persistence;

public sealed class CatalogueStore : ICatalogueStore
{
    private readonly ApplicationDbContext _dbContext;

    public CatalogueStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ServiceCategory>> GetCategoriesAsync(
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.ServiceCategories.AsQueryable();
        if (activeOnly)
        {
            query = query.Where(category => category.IsActive);
        }

        return await query
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Service>> GetServicesAsync(
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Services
            .Include(service => service.Category)
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(service => service.IsActive && service.Category.IsActive);
        }

        return await query
            .OrderBy(service => service.Category.Name)
            .ThenBy(service => service.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<ServiceCategory?> FindCategoryByIdAsync(int categoryId, CancellationToken cancellationToken)
    {
        return _dbContext.ServiceCategories.FirstOrDefaultAsync(
            category => category.Id == categoryId,
            cancellationToken);
    }

    public Task<Service?> FindServiceByIdAsync(int serviceId, CancellationToken cancellationToken)
    {
        return _dbContext.Services
            .Include(service => service.Category)
            .FirstOrDefaultAsync(service => service.Id == serviceId, cancellationToken);
    }

    public async Task<IReadOnlyList<ProviderService>> GetActiveOffersOfServiceAsync(
        int serviceId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderServices
            .Where(offeredService => offeredService.ServiceId == serviceId && offeredService.IsActive)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> CategoryNameExistsAsync(string name, CancellationToken cancellationToken)
    {
        return _dbContext.ServiceCategories.AnyAsync(
            category => category.Name == name,
            cancellationToken);
    }

    public Task<bool> ServiceNameExistsAsync(
        int categoryId,
        string name,
        CancellationToken cancellationToken,
        int? excludingServiceId = null)
    {
        return _dbContext.Services.AnyAsync(
            service =>
                service.IsActive &&
                service.CategoryId == categoryId &&
                service.Name == name &&
                (excludingServiceId == null || service.Id != excludingServiceId),
            cancellationToken);
    }

    public async Task AddCategoryAsync(ServiceCategory category, CancellationToken cancellationToken)
    {
        await _dbContext.ServiceCategories.AddAsync(category, cancellationToken);
    }

    public async Task AddServiceAsync(Service service, CancellationToken cancellationToken)
    {
        await _dbContext.Services.AddAsync(service, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
