using SmartService.Application.Account.Dtos;
using SmartService.Application.Addresses;
using SmartService.Application.Catalogue;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;

namespace SmartService.Application.Providers;

internal static class ProviderProfileMapper
{
    public static ProviderProfileResponse ToResponse(ProviderProfile profile)
    {
        var categories = profile.CategoryExperiences
            .OrderBy(experience => experience.Category.Name)
            .Select(experience => new ProviderCategoryResponse(
                experience.CategoryId,
                experience.Category.Name,
                experience.ExperienceYears))
            .ToArray();

        var services = profile.OfferedServices
            .Where(offeredService => offeredService.IsActive)
            .Select(offeredService => ToServiceResponse(
                offeredService.Id,
                offeredService.Service,
                offeredService.IndicativePrice))
            .ToArray();

        return new ProviderProfileResponse(
            profile.Id,
            profile.UserId,
            profile.BusinessName,
            profile.Description,
            profile.Address,
            PostalAddressRules.ToResponse(profile),
            profile.Latitude,
            profile.Longitude,
            profile.ServiceRadiusKm,
            profile.VerificationStatus.ToString(),
            profile.AverageRating,
            profile.IsAvailable,
            profile.IsActive,
            profile.RateCardAcceptedAtUtc,
            RateCardCalculator.CommissionPercent,
            profile.IdentityDocumentType?.ToString(),
            profile.IdentityDocumentNumber,
            profile.IdentityDocumentFileName,
            categories,
            services,
            profile.ProfileVersion,
            profile.SubmittedAtUtc,
            profile.IsResubmission,
            profile.RejectionReason,
            profile.Revision is null ? null : ToRevisionResponse(profile, profile.Revision));
    }

    public static ProviderProfileResponse ToAdminResponse(
        ProviderProfile profile,
        AccountProfileResponse? account,
        IReadOnlyList<ProviderVerificationEvent> history)
    {
        var response = ToResponse(profile);
        return response with
        {
            Revision = ProviderRevisionRules.HasPendingRevision(profile) ? response.Revision : null,
            Account = account,
            VerificationHistory = history
                .Select(change => new ProviderVerificationEventResponse(
                    change.Id,
                    change.Action.ToString(),
                    change.IsRevision,
                    change.Reason,
                    change.ActorName,
                    change.OccurredAtUtc))
                .ToArray()
        };
    }

    public static AdminProviderSummaryResponse ToSummary(ProviderProfile profile)
    {
        return new AdminProviderSummaryResponse(
            profile.Id,
            profile.BusinessName,
            profile.Address,
            profile.VerificationStatus.ToString(),
            profile.IsActive,
            profile.OfferedServices.Count(offeredService => offeredService.IsActive),
            profile.ProfileVersion,
            ProviderRevisionRules.HasPendingRevision(profile),
            profile.IsResubmission,
            profile.SubmittedAtUtc);
    }

    private static ProviderRevisionResponse ToRevisionResponse(
        ProviderProfile profile,
        ProviderProfileRevision revision)
    {
        var categories = revision.Categories
            .OrderBy(category => category.Category.Name)
            .Select(category => new ProviderCategoryResponse(
                category.CategoryId,
                category.Category.Name,
                category.ExperienceYears))
            .ToArray();

        var services = ProviderRevisionRules.ActiveServices(revision)
            .Select(service => ToServiceResponse(service.Id, service.Service, service.IndicativePrice))
            .ToArray();

        return new ProviderRevisionResponse(
            revision.Status.ToString(),
            ProviderRevisionRules.RequiresReview(profile, revision),
            revision.FullName,
            revision.BusinessName,
            revision.Address,
            PostalAddressRules.ToResponse(revision),
            revision.Latitude,
            revision.Longitude,
            revision.RateCardAcceptedAtUtc,
            revision.IdentityDocumentType?.ToString(),
            revision.IdentityDocumentNumber,
            revision.IdentityDocumentFileName,
            ProviderRevisionRules.HasNewIdentityDocument(profile, revision),
            categories,
            services);
    }

    private static ProviderServiceResponse ToServiceResponse(int id, Service service, decimal indicativePrice)
    {
        var rateCard = RateCardCalculator.Calculate(indicativePrice);

        return new ProviderServiceResponse(
            id,
            service.Id,
            service.CategoryId,
            service.Name,
            service.Category.Name,
            rateCard.CustomerPrice,
            rateCard.CommissionPercent,
            rateCard.CommissionAmount,
            rateCard.PartnerTakeHome);
    }
}
