using Microsoft.EntityFrameworkCore;
using SmartService.Application.Recommendations;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Infrastructure.Persistence;

public sealed class RecommendationStore : IRecommendationStore
{
    private readonly ApplicationDbContext _dbContext;

    public RecommendationStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProviderProfile>> ListCandidateProvidersAsync(
        int serviceId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ProviderProfiles
            .AsNoTracking()
            .Include(profile => profile.CategoryExperiences)
            .Include(profile => profile.OfferedServices)
            .Where(profile =>
                profile.VerificationStatus == VerificationStatus.Verified
                && profile.IsActive
                && profile.IsAvailable
                && profile.OfferedServices.Any(offered => offered.ServiceId == serviceId && offered.IsActive))
            .ToListAsync(cancellationToken);
    }
}
