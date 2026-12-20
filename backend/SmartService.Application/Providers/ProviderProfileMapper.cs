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
            .Select(ToServiceResponse)
            .ToArray();

        return new ProviderProfileResponse(
            profile.Id,
            profile.UserId,
            profile.BusinessName,
            profile.Description,
            profile.Address,
            profile.Latitude,
            profile.Longitude,
            profile.ServiceRadiusKm,
            profile.VerificationStatus.ToString(),
            profile.AverageRating,
            profile.IsAvailable,
            profile.IsActive,
            profile.RateCardAcceptedAtUtc,
            profile.IdentityDocumentType?.ToString(),
            profile.IdentityDocumentNumber,
            profile.IdentityDocumentFileName,
            categories,
            services);
    }

    public static AdminProviderSummaryResponse ToSummary(ProviderProfile profile)
    {
        return new AdminProviderSummaryResponse(
            profile.Id,
            profile.BusinessName,
            profile.Address,
            profile.VerificationStatus.ToString(),
            profile.IsActive,
            profile.OfferedServices.Count(offeredService => offeredService.IsActive));
    }

    private static ProviderServiceResponse ToServiceResponse(ProviderService offeredService)
    {
        var rateCard = RateCardCalculator.Calculate(
            offeredService.IndicativePrice,
            offeredService.Service.KitDeduction);

        return new ProviderServiceResponse(
            offeredService.Id,
            offeredService.ServiceId,
            offeredService.Service.CategoryId,
            offeredService.Service.Name,
            offeredService.Service.Category.Name,
            rateCard.CustomerPrice,
            rateCard.CommissionPercent,
            rateCard.CommissionAmount,
            rateCard.KitDeduction,
            rateCard.PartnerTakeHome);
    }
}
