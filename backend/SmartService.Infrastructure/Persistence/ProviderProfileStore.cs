using Microsoft.EntityFrameworkCore;
using SmartService.Application.Common;
using SmartService.Application.Common.Exceptions;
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
        if (verificationStatus == VerificationStatus.PendingVerification)
        {
            return await query
                .Where(profile => profile.VerificationStatus == VerificationStatus.PendingVerification
                    || (profile.Revision != null && profile.Revision.Status == VerificationStatus.PendingVerification))
                .OrderByDescending(profile => profile.SubmittedAtUtc)
                .ThenByDescending(profile => profile.Id)
                .ToListAsync(cancellationToken);
        }

        if (verificationStatus is not null)
        {
            query = query.Where(profile => profile.VerificationStatus == verificationStatus);
        }

        return await query
            .OrderByDescending(profile => profile.Id)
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

    public void RemoveRevision(ProviderProfileRevision revision)
    {
        revision.Provider.Revision = null;
        _dbContext.ProviderProfileRevisions.Remove(revision);
    }

    public void RemoveRevisionCategory(ProviderRevisionCategory category)
    {
        category.Revision.Categories.Remove(category);
        _dbContext.ProviderRevisionCategories.Remove(category);
    }

    public void RemoveRevisionService(ProviderRevisionService service)
    {
        service.Revision.Services.Remove(service);
        _dbContext.ProviderRevisionServices.Remove(service);
    }

    public async Task<IReadOnlyList<ProviderVerificationEvent>> ListVerificationHistoryAsync(
        int providerId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderVerificationEvents
            .AsNoTracking()
            .Where(change => change.ProviderId == providerId)
            .OrderByDescending(change => change.OccurredAtUtc)
            .ThenByDescending(change => change.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        return EfStoreTransaction.BeginAsync(_dbContext, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(
                "This provider profile was just changed. Reload and try again.",
                exception);
        }
    }

    private IQueryable<ProviderProfile> QueryProfiles()
    {
        return _dbContext.ProviderProfiles
            .Include(profile => profile.CategoryExperiences)
            .ThenInclude(experience => experience.Category)
            .Include(profile => profile.OfferedServices)
            .ThenInclude(offeredService => offeredService.Service)
            .ThenInclude(service => service.Category)
            .Include(profile => profile.Revision)
            .ThenInclude(revision => revision!.Categories)
            .ThenInclude(category => category.Category)
            .Include(profile => profile.Revision)
            .ThenInclude(revision => revision!.Services)
            .ThenInclude(service => service.Service)
            .ThenInclude(service => service.Category)
            .AsSplitQuery();
    }
}
