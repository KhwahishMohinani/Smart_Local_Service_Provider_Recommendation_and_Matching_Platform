using SmartService.Application.Common;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

public interface IProviderProfileStore
{
    Task<ProviderProfile?> FindByUserIdAsync(string userId, CancellationToken cancellationToken);

    Task<ProviderProfile?> FindByIdAsync(int providerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProviderProfile>> ListAsync(
        VerificationStatus? verificationStatus,
        CancellationToken cancellationToken);

    Task AddAsync(ProviderProfile profile, CancellationToken cancellationToken);

    Task AddOfferedServiceAsync(ProviderService offeredService, CancellationToken cancellationToken);

    void RemoveOfferedService(ProviderService offeredService);

    void RemoveCategoryExperience(ProviderCategory categoryExperience);

    void RemoveRevision(ProviderProfileRevision revision);

    void RemoveRevisionCategory(ProviderRevisionCategory category);

    void RemoveRevisionService(ProviderRevisionService service);

    Task<IReadOnlyList<ProviderVerificationEvent>> ListVerificationHistoryAsync(
        int providerId,
        CancellationToken cancellationToken);

    Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
