using Microsoft.EntityFrameworkCore;
using SmartService.Application.Providers;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class ProviderProfileStore : IProviderProfileStore
{
    private readonly ApplicationDbContext _dbContext;

    public ProviderProfileStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ProviderProfile?> FindByUserIdAsync(string userId, CancellationToken cancellationToken)
    {
        return QueryProfiles()
            .FirstOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);
    }

    public Task<ProviderProfile?> FindByIdAsync(int providerId, CancellationToken cancellationToken)
    {
        return QueryProfiles()
            .FirstOrDefaultAsync(profile => profile.Id == providerId, cancellationToken);
    }

    public async Task<IReadOnlyList<ProviderProfile>> ListAsync(
        VerificationStatus? verificationStatus,
        CancellationToken cancellationToken)
    {
        var query = QueryProfiles();
        if (verificationStatus is not null)
        {
            query = query.Where(profile => profile.VerificationStatus == verificationStatus);
        }

        return await query
            .OrderBy(profile => profile.BusinessName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ProviderProfile profile, CancellationToken cancellationToken)
    {
        await _dbContext.ProviderProfiles.AddAsync(profile, cancellationToken);
    }

    public async Task AddOfferedServiceAsync(ProviderService offeredService, CancellationToken cancellationToken)
    {
        await _dbContext.ProviderServices.AddAsync(offeredService, cancellationToken);
    }

    public void RemoveOfferedService(ProviderService offeredService)
    {
        _dbContext.ProviderServices.Remove(offeredService);
    }

    public void RemoveCategoryExperience(ProviderCategory categoryExperience)
    {
        _dbContext.ProviderCategories.Remove(categoryExperience);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<ProviderProfile> QueryProfiles()
    {
        return _dbContext.ProviderProfiles
            .Include(profile => profile.CategoryExperiences)
            .ThenInclude(experience => experience.Category)
            .Include(profile => profile.OfferedServices)
            .ThenInclude(offeredService => offeredService.Service)
            .ThenInclude(service => service.Category);
    }
}
