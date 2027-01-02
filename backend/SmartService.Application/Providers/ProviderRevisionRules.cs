using SmartService.Domain.Addresses;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

internal static class ProviderRevisionRules
{
    public static bool IsSameText(string? current, string? next)
    {
        return string.Equals(current?.Trim(), next?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsAwaitingReview(ProviderProfile profile)
    {
        return profile.VerificationStatus == VerificationStatus.PendingVerification || HasPendingRevision(profile);
    }

    public static bool HasPendingRevision(ProviderProfile profile)
    {
        return profile.Revision?.Status == VerificationStatus.PendingVerification;
    }

    public static ProviderProfileRevision GetOrCreateRevision(ProviderProfile profile)
    {
        if (profile.Revision is not null)
        {
            return profile.Revision;
        }

        profile.Revision = new ProviderProfileRevision
        {
            ProviderId = profile.Id,
            Provider = profile,
            BusinessName = profile.BusinessName,
            Latitude = profile.Latitude,
            Longitude = profile.Longitude,
            GeocodePrecision = profile.GeocodePrecision,
            RateCardAcceptedAtUtc = profile.RateCardAcceptedAtUtc,
            IdentityDocumentType = profile.IdentityDocumentType,
            IdentityDocumentNumber = profile.IdentityDocumentNumber,
            IdentityDocumentFileName = profile.IdentityDocumentFileName,
            IdentityDocumentContentType = profile.IdentityDocumentContentType,
            IdentityDocumentStoredName = profile.IdentityDocumentStoredName
        };
        PostalAddress.Copy(profile, profile.Revision);
        return profile.Revision;
    }

    public static bool HasNewIdentityDocument(ProviderProfile profile, ProviderProfileRevision revision)
    {
        return !string.Equals(
            profile.IdentityDocumentStoredName,
            revision.IdentityDocumentStoredName,
            StringComparison.Ordinal);
    }

    public static bool HasIdentityChanges(ProviderProfile profile, ProviderProfileRevision revision)
    {
        return profile.IdentityDocumentType != revision.IdentityDocumentType
            || profile.IdentityDocumentNumber != revision.IdentityDocumentNumber
            || HasNewIdentityDocument(profile, revision);
    }

    public static bool RequiresReview(ProviderProfile profile, ProviderProfileRevision revision)
    {
        return revision.FullName is not null
            || !IsSameText(profile.BusinessName, revision.BusinessName)
            || !IsSameText(profile.Address, revision.Address)
            || HasIdentityChanges(profile, revision)
            || revision.Categories.Count > 0
            || ActiveServices(revision).Any(service => NeedsReview(profile, revision, service));
    }

    public static bool IsEmpty(ProviderProfile profile, ProviderProfileRevision revision)
    {
        return !RequiresReview(profile, revision) && !ActiveServices(revision).Any();
    }

    public static bool NeedsReview(
        ProviderProfile profile,
        ProviderProfileRevision revision,
        ProviderRevisionService service)
    {
        var categoryId = service.Service.CategoryId;
        return !IsApprovedCategory(profile, categoryId)
            || revision.Categories.Any(category => category.CategoryId == categoryId);
    }

    public static bool IsApprovedCategory(ProviderProfile profile, int categoryId)
    {
        return profile.CategoryExperiences.Any(experience => experience.CategoryId == categoryId)
            && profile.OfferedServices.Any(service => service.IsActive && service.Service.CategoryId == categoryId);
    }

    public static IEnumerable<ProviderRevisionService> ActiveServices(ProviderProfileRevision revision)
    {
        return revision.Services.Where(service => service.Service.IsActive && service.Service.Category.IsActive);
    }

    public static string? RevisionOnlyDocument(ProviderProfile profile)
    {
        return profile.Revision is { } revision && HasNewIdentityDocument(profile, revision)
            ? revision.IdentityDocumentStoredName
            : null;
    }
}
