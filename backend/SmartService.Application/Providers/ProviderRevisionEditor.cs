using SmartService.Domain.Addresses;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

internal sealed class ProviderRevisionEditor
{
    private readonly IProviderProfileStore _store;

    public ProviderRevisionEditor(IProviderProfileStore store)
    {
        _store = store;
    }

    public void SetExperience(ProviderProfile profile, ServiceCategory category, int experienceYears)
    {
        var revision = ProviderRevisionRules.GetOrCreateRevision(profile);
        var staged = revision.Categories.FirstOrDefault(item => item.CategoryId == category.Id);
        var approved = profile.CategoryExperiences.FirstOrDefault(item => item.CategoryId == category.Id);

        if (approved?.ExperienceYears == experienceYears && ProviderRevisionRules.IsApprovedCategory(profile, category.Id))
        {
            if (staged is not null)
            {
                _store.RemoveRevisionCategory(staged);
            }

            return;
        }

        if (staged is null)
        {
            revision.Categories.Add(new ProviderRevisionCategory
            {
                RevisionId = revision.Id,
                Revision = revision,
                CategoryId = category.Id,
                Category = category,
                ExperienceYears = experienceYears
            });
            return;
        }

        staged.ExperienceYears = experienceYears;
    }

    public void AddService(ProviderProfile profile, Service catalogueService)
    {
        var revision = ProviderRevisionRules.GetOrCreateRevision(profile);
        revision.Services.Add(new ProviderRevisionService
        {
            RevisionId = revision.Id,
            Revision = revision,
            ServiceId = catalogueService.Id,
            Service = catalogueService,
            IndicativePrice = catalogueService.CustomerPrice
        });
        revision.RateCardAcceptedAtUtc = null;
    }

    public void RemoveService(ProviderProfile profile, ProviderRevisionService service)
    {
        _store.RemoveRevisionService(service);
        PruneUnusedCategory(profile, service.Service.CategoryId);
    }

    public void PruneUnusedCategory(ProviderProfile profile, int categoryId)
    {
        if (profile.Revision is not { } revision)
        {
            return;
        }

        var staged = revision.Categories.FirstOrDefault(item => item.CategoryId == categoryId);
        var hasStagedServices = ProviderRevisionRules.ActiveServices(revision)
            .Any(service => service.Service.CategoryId == categoryId);
        if (staged is not null && !hasStagedServices && !ProviderRevisionRules.IsApprovedCategory(profile, categoryId))
        {
            _store.RemoveRevisionCategory(staged);
        }
    }

    /// <summary>
    /// Returns a changed revision to draft and drops it once nothing differs from the live profile.
    /// </summary>
    public void Settle(ProviderProfile profile)
    {
        if (profile.Revision is not { } revision)
        {
            return;
        }

        revision.Status = VerificationStatus.Draft;
        if (ProviderRevisionRules.IsEmpty(profile, revision))
        {
            _store.RemoveRevision(revision);
        }
    }

    public async Task PublishAsync(
        ProviderProfile profile,
        IEnumerable<ProviderRevisionService> services,
        CancellationToken cancellationToken)
    {
        foreach (var service in services.ToArray())
        {
            var existing = profile.OfferedServices.FirstOrDefault(item => item.ServiceId == service.ServiceId);
            if (existing is null)
            {
                await _store.AddOfferedServiceAsync(
                    new ProviderService
                    {
                        ProviderId = profile.Id,
                        ServiceId = service.ServiceId,
                        IndicativePrice = service.IndicativePrice,
                        IsActive = true,
                        Service = service.Service
                    },
                    cancellationToken);
            }
            else
            {
                existing.IsActive = true;
                existing.IndicativePrice = service.IndicativePrice;
            }

            _store.RemoveRevisionService(service);
        }
    }

    public async Task ApplyAsync(ProviderProfile profile, CancellationToken cancellationToken)
    {
        var revision = profile.Revision!;
        profile.BusinessName = revision.BusinessName;
        PostalAddress.Copy(revision, profile);
        profile.Latitude = revision.Latitude;
        profile.Longitude = revision.Longitude;
        profile.GeocodePrecision = revision.GeocodePrecision;
        profile.RateCardAcceptedAtUtc = revision.RateCardAcceptedAtUtc;
        profile.IdentityDocumentType = revision.IdentityDocumentType;
        profile.IdentityDocumentNumber = revision.IdentityDocumentNumber;
        profile.IdentityDocumentFileName = revision.IdentityDocumentFileName;
        profile.IdentityDocumentContentType = revision.IdentityDocumentContentType;
        profile.IdentityDocumentStoredName = revision.IdentityDocumentStoredName;

        foreach (var category in revision.Categories.Where(item => item.Category.IsActive))
        {
            var approved = profile.CategoryExperiences.FirstOrDefault(item => item.CategoryId == category.CategoryId);
            if (approved is null)
            {
                if (!ProviderRevisionRules.ActiveServices(revision).Any(service => service.Service.CategoryId == category.CategoryId))
                {
                    continue;
                }

                profile.CategoryExperiences.Add(new ProviderCategory
                {
                    ProviderId = profile.Id,
                    CategoryId = category.CategoryId,
                    Category = category.Category,
                    ExperienceYears = category.ExperienceYears
                });
            }
            else
            {
                approved.ExperienceYears = category.ExperienceYears;
            }
        }

        await PublishAsync(profile, ProviderRevisionRules.ActiveServices(revision), cancellationToken);
        _store.RemoveRevision(revision);
    }
}
