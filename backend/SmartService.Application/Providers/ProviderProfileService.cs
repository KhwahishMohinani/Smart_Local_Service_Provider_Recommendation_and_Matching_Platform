using SmartService.Application.Catalogue;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

public sealed class ProviderProfileService : IProviderProfileService
{
    private readonly IProviderProfileStore _providerProfileStore;
    private readonly ICatalogueStore _catalogueStore;
    private readonly IGeocodingService _geocodingService;
    private readonly IIdentityDocumentStore _identityDocumentStore;

    public ProviderProfileService(
        IProviderProfileStore providerProfileStore,
        ICatalogueStore catalogueStore,
        IGeocodingService geocodingService,
        IIdentityDocumentStore identityDocumentStore)
    {
        _providerProfileStore = providerProfileStore;
        _catalogueStore = catalogueStore;
        _geocodingService = geocodingService;
        _identityDocumentStore = identityDocumentStore;
    }

    public async Task<ProviderProfileResponse> GetOwnProfileAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return ProviderProfileMapper.ToResponse(profile);
    }

    public async Task<ProviderProfileResponse> UpdateOwnProfileAsync(
        string userId,
        UpdateProviderProfileRequest request,
        CancellationToken cancellationToken)
    {
        ValidateProfile(request);

        var profile = await _providerProfileStore.FindByUserIdAsync(userId, cancellationToken);
        var coordinates = await ResolveCoordinatesAsync(profile, request.Address, cancellationToken);
        if (profile is null)
        {
            profile = new ProviderProfile { UserId = userId };
            ApplyProfileChanges(profile, request, coordinates);
            await _providerProfileStore.AddAsync(profile, cancellationToken);
        }
        else
        {
            var reviewedDetailsChanged = HasReviewedDetailsChanged(profile, request);
            ApplyProfileChanges(profile, request, coordinates);
            if (reviewedDetailsChanged)
            {
                RequireReverification(profile);
            }
        }

        await _providerProfileStore.SaveChangesAsync(cancellationToken);
        var savedProfile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return ProviderProfileMapper.ToResponse(savedProfile);
    }

    public async Task<ProviderProfileResponse> UpdateOwnIdentityAsync(
        string userId,
        UpdateProviderIdentityRequest request,
        CancellationToken cancellationToken)
    {
        var documentType = IdentityDocumentPolicy.ParseDocumentType(request.DocumentType);
        var documentNumber = IdentityDocumentPolicy.NormalizeDocumentNumber(documentType, request.DocumentNumber);
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var previousStoredName = profile.IdentityDocumentStoredName;
        var identityChanged = profile.IdentityDocumentType != documentType
            || profile.IdentityDocumentNumber != documentNumber;
        string? newStoredName = null;

        if (request.FileContent is not null)
        {
            var contentType = await IdentityDocumentPolicy.ValidateFileAsync(request, cancellationToken);
            newStoredName = await _identityDocumentStore.SaveAsync(
                profile.Id,
                request.OriginalFileName!,
                request.FileContent,
                cancellationToken);

            profile.IdentityDocumentFileName = Path.GetFileName(request.OriginalFileName);
            profile.IdentityDocumentContentType = contentType;
            profile.IdentityDocumentStoredName = newStoredName;
            identityChanged = true;
        }
        else if (string.IsNullOrWhiteSpace(profile.IdentityDocumentStoredName))
        {
            throw new RequestValidationException("Upload a scan or photo of the identity document.");
        }

        profile.IdentityDocumentType = documentType;
        profile.IdentityDocumentNumber = documentNumber;
        if (identityChanged)
        {
            RequireReverification(profile);
        }

        try
        {
            await _providerProfileStore.SaveChangesAsync(cancellationToken);
        }
        catch when (newStoredName is not null)
        {
            await _identityDocumentStore.DeleteAsync(profile.Id, newStoredName, CancellationToken.None);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(previousStoredName)
            && !string.Equals(previousStoredName, profile.IdentityDocumentStoredName, StringComparison.Ordinal))
        {
            await _identityDocumentStore.DeleteAsync(profile.Id, previousStoredName, cancellationToken);
        }

        var savedProfile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return ProviderProfileMapper.ToResponse(savedProfile);
    }

    public async Task<IdentityDocumentFile> GetOwnIdentityDocumentAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return await _identityDocumentStore.OpenProfileDocumentAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> AddOwnServicesAsync(
        string userId,
        AddProviderServicesRequest request,
        CancellationToken cancellationToken)
    {
        var serviceIds = ValidateOfferedServices(request);
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        EnsureIdentityProofIsComplete(profile);
        var catalogueServices = await LoadCatalogueServicesAsync(serviceIds, cancellationToken);
        var category = EnsureServicesShareCategory(catalogueServices);

        UpsertCategoryExperience(profile, category, request.ExperienceYears);

        foreach (var catalogueService in catalogueServices)
        {
            EnsureServiceCanBeOffered(profile, catalogueService);
            await _providerProfileStore.AddOfferedServiceAsync(
                CreateOfferedService(profile.Id, catalogueService),
                cancellationToken);
        }

        profile.RateCardAcceptedAtUtc = null;
        RequireReverification(profile);
        await _providerProfileStore.SaveChangesAsync(cancellationToken);

        var updatedProfile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return ProviderProfileMapper.ToResponse(updatedProfile);
    }

    public async Task<ProviderProfileResponse> RemoveOwnServiceAsync(
        string userId,
        int offeredServiceId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var offeredService = profile.OfferedServices.FirstOrDefault(service => service.Id == offeredServiceId)
            ?? throw new ResourceNotFoundException("The offered service was not found.");

        var categoryId = offeredService.Service.CategoryId;
        _providerProfileStore.RemoveOfferedService(offeredService);
        RemoveCategoryExperienceIfUnused(profile, categoryId, offeredServiceId);
        profile.RateCardAcceptedAtUtc = null;
        await _providerProfileStore.SaveChangesAsync(cancellationToken);

        var updatedProfile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return ProviderProfileMapper.ToResponse(updatedProfile);
    }

    public async Task<ProviderProfileResponse> AcceptOwnRateCardAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        if (!profile.OfferedServices.Any(offeredService => offeredService.IsActive))
        {
            throw new RequestValidationException("Add at least one service before accepting the rate card.");
        }

        profile.RateCardAcceptedAtUtc = DateTime.UtcNow;
        await _providerProfileStore.SaveChangesAsync(cancellationToken);
        return ProviderProfileMapper.ToResponse(profile);
    }

    public async Task<ProviderProfileResponse> SubmitOwnProfileForVerificationAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        EnsureProfileCanBeSubmitted(profile);

        profile.VerificationStatus = VerificationStatus.PendingVerification;
        await _providerProfileStore.SaveChangesAsync(cancellationToken);
        return ProviderProfileMapper.ToResponse(profile);
    }

    private async Task<ProviderProfile> GetRequiredOwnProfileAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ForbiddenAccessException("The current provider could not be identified.");
        }

        return await _providerProfileStore.FindByUserIdAsync(userId, cancellationToken)
            ?? throw new ResourceNotFoundException("Create a provider profile before continuing.");
    }

    private async Task<GeoCoordinate> ResolveCoordinatesAsync(
        ProviderProfile? existingProfile,
        string address,
        CancellationToken cancellationToken)
    {
        var trimmedAddress = address.Trim();
        if (existingProfile is not null
            && string.Equals(existingProfile.Address, trimmedAddress, StringComparison.OrdinalIgnoreCase))
        {
            return new GeoCoordinate(existingProfile.Latitude, existingProfile.Longitude);
        }

        return await _geocodingService.GeocodeAsync(trimmedAddress, cancellationToken);
    }

    private static bool HasReviewedDetailsChanged(ProviderProfile profile, UpdateProviderProfileRequest request)
    {
        return !string.Equals(profile.BusinessName, request.BusinessName.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(profile.Address, request.Address.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static void ApplyProfileChanges(
        ProviderProfile profile,
        UpdateProviderProfileRequest request,
        GeoCoordinate coordinates)
    {
        profile.BusinessName = request.BusinessName.Trim();
        profile.Description = request.Description.Trim();
        profile.Address = request.Address.Trim();
        profile.Latitude = coordinates.Latitude;
        profile.Longitude = coordinates.Longitude;
        profile.ServiceRadiusKm = request.ServiceRadiusKm;
        profile.IsAvailable = request.IsAvailable;
    }

    private static void RequireReverification(ProviderProfile profile)
    {
        if (profile.VerificationStatus is VerificationStatus.Verified or VerificationStatus.PendingVerification)
        {
            profile.VerificationStatus = VerificationStatus.Draft;
        }
    }

    private static void ValidateProfile(UpdateProviderProfileRequest request)
    {
        EnsureRequiredText(request.BusinessName, ProviderProfile.BusinessNameMaxLength, "Business name");
        EnsureRequiredText(request.Description, ProviderProfile.DescriptionMaxLength, "Description");
        EnsureRequiredText(request.Address, ProviderProfile.AddressMaxLength, "Address");

        if (request.ServiceRadiusKm <= 0)
        {
            throw new RequestValidationException("Service radius must be greater than zero.");
        }
    }

    private static void EnsureRequiredText(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new RequestValidationException($"{fieldName} is required.");
        }

        if (value.Trim().Length > maxLength)
        {
            throw new RequestValidationException($"{fieldName} must be {maxLength} characters or fewer.");
        }
    }

    private async Task<IReadOnlyList<Service>> LoadCatalogueServicesAsync(
        IReadOnlyList<int> serviceIds,
        CancellationToken cancellationToken)
    {
        var catalogueServices = new List<Service>();

        foreach (var serviceId in serviceIds)
        {
            var catalogueService = await _catalogueStore.FindServiceByIdAsync(serviceId, cancellationToken)
                ?? throw new ResourceNotFoundException("The selected service was not found.");
            catalogueServices.Add(catalogueService);
        }

        return catalogueServices;
    }

    private static IReadOnlyList<int> ValidateOfferedServices(AddProviderServicesRequest request)
    {
        if (request.ServiceIds is null || request.ServiceIds.Count == 0)
        {
            throw new RequestValidationException("Select at least one subcategory.");
        }

        if (request.ServiceIds.Any(serviceId => serviceId <= 0))
        {
            throw new RequestValidationException("A catalogue service is required.");
        }

        if (request.ServiceIds.Distinct().Count() != request.ServiceIds.Count)
        {
            throw new RequestValidationException("Each subcategory can be selected only once.");
        }

        if (request.ExperienceYears < 0)
        {
            throw new RequestValidationException("Experience years cannot be negative.");
        }

        return request.ServiceIds;
    }

    private static ServiceCategory EnsureServicesShareCategory(IReadOnlyList<Service> catalogueServices)
    {
        var categoryIds = catalogueServices.Select(service => service.CategoryId).Distinct().ToArray();
        if (categoryIds.Length != 1)
        {
            throw new RequestValidationException("Select subcategories from one category at a time.");
        }

        return catalogueServices[0].Category;
    }

    private static void EnsureServiceCanBeOffered(ProviderProfile profile, Service catalogueService)
    {
        if (!catalogueService.IsActive || !catalogueService.Category.IsActive)
        {
            throw new RequestValidationException("Only active catalogue services can be offered.");
        }

        if (catalogueService.CustomerPrice <= 0)
        {
            throw new RequestValidationException("The selected service does not have a published customer price.");
        }

        if (profile.OfferedServices.Any(offeredService => offeredService.ServiceId == catalogueService.Id))
        {
            throw new RequestValidationException("This service is already on the provider profile.");
        }
    }

    private static ProviderService CreateOfferedService(int providerId, Service catalogueService)
    {
        return new ProviderService
        {
            ProviderId = providerId,
            ServiceId = catalogueService.Id,
            IndicativePrice = catalogueService.CustomerPrice,
            IsActive = true,
            Service = catalogueService
        };
    }

    private static void UpsertCategoryExperience(
        ProviderProfile profile,
        ServiceCategory category,
        int experienceYears)
    {
        var existingExperience = profile.CategoryExperiences
            .FirstOrDefault(experience => experience.CategoryId == category.Id);

        if (existingExperience is null)
        {
            profile.CategoryExperiences.Add(new ProviderCategory
            {
                ProviderId = profile.Id,
                CategoryId = category.Id,
                ExperienceYears = experienceYears,
                Category = category
            });
            return;
        }

        existingExperience.ExperienceYears = experienceYears;
    }

    private void RemoveCategoryExperienceIfUnused(
        ProviderProfile profile,
        int categoryId,
        int removedOfferedServiceId)
    {
        var stillOffersCategory = profile.OfferedServices.Any(offeredService =>
            offeredService.Id != removedOfferedServiceId
            && offeredService.IsActive
            && offeredService.Service.CategoryId == categoryId);

        if (stillOffersCategory)
        {
            return;
        }

        var categoryExperience = profile.CategoryExperiences
            .FirstOrDefault(experience => experience.CategoryId == categoryId);
        if (categoryExperience is not null)
        {
            _providerProfileStore.RemoveCategoryExperience(categoryExperience);
        }
    }

    private static void EnsureProfileCanBeSubmitted(ProviderProfile profile)
    {
        if (profile.VerificationStatus == VerificationStatus.Verified)
        {
            throw new RequestValidationException("This profile is already verified.");
        }

        if (profile.VerificationStatus == VerificationStatus.Suspended)
        {
            throw new RequestValidationException("A suspended profile cannot be submitted for verification.");
        }

        EnsureIdentityProofIsComplete(profile);

        if (!profile.OfferedServices.Any(offeredService => offeredService.IsActive))
        {
            throw new RequestValidationException("Add at least one service before submitting for verification.");
        }

        if (profile.RateCardAcceptedAtUtc is null)
        {
            throw new RequestValidationException("Accept the rate card before submitting for verification.");
        }
    }

    private static bool HasCompleteIdentityProof(ProviderProfile profile)
    {
        return profile.IdentityDocumentType is not null
            && !string.IsNullOrWhiteSpace(profile.IdentityDocumentNumber)
            && !string.IsNullOrWhiteSpace(profile.IdentityDocumentStoredName);
    }

    private static void EnsureIdentityProofIsComplete(ProviderProfile profile)
    {
        if (!HasCompleteIdentityProof(profile))
        {
            throw new RequestValidationException("Add identity proof before continuing.");
        }
    }
}
