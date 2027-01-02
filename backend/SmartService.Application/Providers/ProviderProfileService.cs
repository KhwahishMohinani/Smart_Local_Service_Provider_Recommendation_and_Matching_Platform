using SmartService.Application.Account;
using SmartService.Application.Addresses;
using SmartService.Application.Catalogue;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Addresses;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Providers;

public sealed class ProviderProfileService : IProviderProfileService
{
    private readonly IProviderProfileStore _providerProfileStore;
    private readonly ICatalogueStore _catalogueStore;
    private readonly IGeocodingService _geocodingService;
    private readonly IIdentityDocumentStore _identityDocumentStore;
    private readonly IAccountProfileStore _accountProfileStore;
    private readonly ProviderRevisionEditor _revisionEditor;

    public ProviderProfileService(
        IProviderProfileStore providerProfileStore,
        ICatalogueStore catalogueStore,
        IGeocodingService geocodingService,
        IIdentityDocumentStore identityDocumentStore,
        IAccountProfileStore accountProfileStore)
    {
        _providerProfileStore = providerProfileStore;
        _catalogueStore = catalogueStore;
        _geocodingService = geocodingService;
        _identityDocumentStore = identityDocumentStore;
        _accountProfileStore = accountProfileStore;
        _revisionEditor = new ProviderRevisionEditor(providerProfileStore);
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
        var postalAddress = PostalAddressRules.Normalize(request.Address);

        var profile = await _providerProfileStore.FindByUserIdAsync(userId, cancellationToken);
        var coordinates = await ResolveCoordinatesAsync(profile, postalAddress, cancellationToken);
        if (profile is null)
        {
            profile = new ProviderProfile { UserId = userId };
            ApplyProfileChanges(profile, request, postalAddress, coordinates);
            await _providerProfileStore.AddAsync(profile, cancellationToken);
        }
        else if (IsVerified(profile))
        {
            ApplyVerifiedProfileChanges(profile, request, postalAddress, coordinates);
        }
        else
        {
            var reviewedDetailsChanged = HasReviewedDetailsChanged(profile, request, postalAddress);
            ApplyProfileChanges(profile, request, postalAddress, coordinates);
            if (reviewedDetailsChanged)
            {
                WithdrawPendingSubmission(profile);
            }
        }

        return await SaveAndMapAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> UpdateOwnIdentityAsync(
        string userId,
        UpdateProviderIdentityRequest request,
        CancellationToken cancellationToken)
    {
        var documentType = IdentityDocumentPolicy.ParseDocumentType(request.DocumentType);
        var documentNumber = IdentityDocumentPolicy.NormalizeDocumentNumber(documentType, request.DocumentNumber);
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var current = CurrentIdentity(profile);
        var next = current with { Type = documentType, Number = documentNumber };
        string? newStoredName = null;

        if (request.FileContent is not null)
        {
            var contentType = await IdentityDocumentPolicy.ValidateFileAsync(request, cancellationToken);
            newStoredName = await _identityDocumentStore.SaveAsync(
                profile.Id,
                request.OriginalFileName!,
                request.FileContent,
                cancellationToken);

            next = next with
            {
                FileName = Path.GetFileName(request.OriginalFileName),
                ContentType = contentType,
                StoredName = newStoredName
            };
        }
        else if (string.IsNullOrWhiteSpace(current.StoredName))
        {
            throw new RequestValidationException("Upload a scan or photo of the identity document.");
        }
        else if (current.Type != documentType)
        {
            if (!IsVerified(profile) || profile.IdentityDocumentType != documentType)
            {
                throw new RequestValidationException(
                    "Upload a new scan or photo when you change the document type.");
            }

            var approved = LiveIdentity(profile);
            next = next with
            {
                FileName = approved.FileName,
                ContentType = approved.ContentType,
                StoredName = approved.StoredName
            };
        }

        if (next == current)
        {
            return ProviderProfileMapper.ToResponse(profile);
        }

        var replacedDocument = IsVerified(profile)
            ? ProviderRevisionRules.RevisionOnlyDocument(profile)
            : profile.IdentityDocumentStoredName;
        StoreIdentity(profile, next);

        try
        {
            await SaveAsync(profile, cancellationToken);
        }
        catch when (newStoredName is not null)
        {
            await _identityDocumentStore.DeleteAsync(profile.Id, newStoredName, CancellationToken.None);
            throw;
        }

        if (!string.Equals(replacedDocument, next.StoredName, StringComparison.Ordinal))
        {
            await _identityDocumentStore.DeleteIfPresentAsync(profile.Id, replacedDocument, cancellationToken);
        }

        var savedProfile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return ProviderProfileMapper.ToResponse(savedProfile);
    }

    public async Task<IdentityDocumentFile> GetOwnIdentityDocumentAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        return profile.Revision is null
            ? await _identityDocumentStore.OpenProfileDocumentAsync(profile, cancellationToken)
            : await _identityDocumentStore.OpenRevisionDocumentAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> AddOwnServicesAsync(
        string userId,
        AddProviderServicesRequest request,
        CancellationToken cancellationToken)
    {
        var serviceIds = ValidateOfferedServices(request);
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        ProviderVerificationRules.EnsureIdentityProofIsComplete(profile);
        var catalogueServices = await LoadCatalogueServicesAsync(serviceIds, cancellationToken);
        var category = EnsureServicesShareCategory(catalogueServices);

        foreach (var catalogueService in catalogueServices)
        {
            EnsureServiceCanBeOffered(profile, catalogueService);
        }

        if (IsVerified(profile))
        {
            _revisionEditor.SetExperience(profile, category, request.ExperienceYears);
            foreach (var catalogueService in catalogueServices)
            {
                _revisionEditor.AddService(profile, catalogueService);
            }

            _revisionEditor.Settle(profile);
        }
        else
        {
            UpsertCategoryExperience(profile, category, request.ExperienceYears);
            foreach (var catalogueService in catalogueServices)
            {
                await _providerProfileStore.AddOfferedServiceAsync(
                    CreateOfferedService(profile.Id, catalogueService),
                    cancellationToken);
            }

            profile.RateCardAcceptedAtUtc = null;
            WithdrawPendingSubmission(profile);
        }

        return await SaveAndMapAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> RemoveOwnServiceAsync(
        string userId,
        int offeredServiceId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var offeredService = profile.OfferedServices.FirstOrDefault(service => service.Id == offeredServiceId)
            ?? throw new ResourceNotFoundException("The offered service was not found.");
        EnsureServiceCanBeRemoved(profile, offeredService);

        var category = offeredService.Service.Category;
        var experienceYears = CurrentExperience(profile, category.Id);
        _providerProfileStore.RemoveOfferedService(offeredService);
        profile.OfferedServices.Remove(offeredService);
        RemoveCategoryExperienceIfUnused(profile, category.Id);
        UpdateStagedCategoryAfterRemoval(profile, category, experienceYears);

        return await SaveAndMapAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> RemoveOwnPendingServiceAsync(
        string userId,
        int serviceId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var revision = profile.Revision;
        var service = revision?.Services.FirstOrDefault(item => item.ServiceId == serviceId);
        if (revision is null || service is null)
        {
            throw new ResourceNotFoundException("The offered service was not found.");
        }

        var wasReviewed = ProviderRevisionRules.NeedsReview(profile, revision, service);
        _revisionEditor.RemoveService(profile, service);
        if (!ProviderRevisionRules.ActiveServices(revision).Any())
        {
            revision.RateCardAcceptedAtUtc ??= profile.RateCardAcceptedAtUtc;
        }

        if (wasReviewed || ProviderRevisionRules.IsEmpty(profile, revision))
        {
            _revisionEditor.Settle(profile);
        }

        return await SaveAndMapAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> UpdateOwnExperienceAsync(
        string userId,
        int categoryId,
        UpdateProviderExperienceRequest request,
        CancellationToken cancellationToken)
    {
        EnsureExperienceIsValid(request.ExperienceYears);
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var category = profile.CategoryExperiences.FirstOrDefault(item => item.CategoryId == categoryId)?.Category
            ?? profile.Revision?.Categories.FirstOrDefault(item => item.CategoryId == categoryId)?.Category
            ?? throw new ResourceNotFoundException("This category is not on the provider profile.");

        if (CurrentExperience(profile, categoryId) == request.ExperienceYears)
        {
            return ProviderProfileMapper.ToResponse(profile);
        }

        if (IsVerified(profile))
        {
            _revisionEditor.SetExperience(profile, category, request.ExperienceYears);
            _revisionEditor.Settle(profile);
            await PublishAcceptedServicesAsync(profile, cancellationToken);
        }
        else
        {
            UpsertCategoryExperience(profile, category, request.ExperienceYears);
            WithdrawPendingSubmission(profile);
        }

        return await SaveAndMapAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> DiscardOwnRevisionAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        var revision = profile.Revision
            ?? throw new ResourceNotFoundException("There are no pending profile changes.");
        var revisionDocument = ProviderRevisionRules.RevisionOnlyDocument(profile);

        _providerProfileStore.RemoveRevision(revision);
        var response = await SaveAndMapAsync(profile, cancellationToken);
        await _identityDocumentStore.DeleteIfPresentAsync(profile.Id, revisionDocument, cancellationToken);
        return response;
    }

    public async Task<bool> StageOrApplyFullNameChangeAsync(
        string userId,
        string currentFullName,
        string nextFullName,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileStore.FindByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return false;
        }

        var isReviewedChange = !ProviderRevisionRules.IsSameText(currentFullName, nextFullName);
        if (IsVerified(profile))
        {
            if (!isReviewedChange && profile.Revision?.FullName is null)
            {
                return false;
            }

            var revision = ProviderRevisionRules.GetOrCreateRevision(profile);
            revision.FullName = isReviewedChange ? nextFullName : null;
            _revisionEditor.Settle(profile);
            await SaveAsync(profile, cancellationToken);
            return isReviewedChange;
        }

        if (isReviewedChange && profile.VerificationStatus == VerificationStatus.PendingVerification)
        {
            WithdrawPendingSubmission(profile);
            await SaveAsync(profile, cancellationToken);
        }

        return false;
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
        if (profile.Revision is { } revision)
        {
            revision.RateCardAcceptedAtUtc = profile.RateCardAcceptedAtUtc;
            await PublishAcceptedServicesAsync(profile, cancellationToken);
        }

        return await SaveAndMapAsync(profile, cancellationToken);
    }

    public async Task<ProviderProfileResponse> SubmitOwnProfileForVerificationAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var profile = await GetRequiredOwnProfileAsync(userId, cancellationToken);
        EnsureProfileCanBeSubmitted(profile);

        var history = await _providerProfileStore.ListVerificationHistoryAsync(profile.Id, cancellationToken);
        profile.IsResubmission = profile.Revision is not null
            || profile.VerificationStatus == VerificationStatus.Rejected
            || history.Count > 0;
        profile.SubmittedAtUtc = DateTime.UtcNow;
        profile.RejectionReason = null;

        if (profile.Revision is { } revision)
        {
            revision.Status = VerificationStatus.PendingVerification;
        }
        else
        {
            profile.VerificationStatus = VerificationStatus.PendingVerification;
        }

        var account = await _accountProfileStore.FindAsync(userId, cancellationToken);
        ProviderVerificationRules.RecordEvent(
            profile,
            ProviderVerificationAction.Submitted,
            userId,
            account?.FullName ?? profile.BusinessName);

        return await SaveAndMapAsync(profile, cancellationToken);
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

    private Task SaveAsync(ProviderProfile profile, CancellationToken cancellationToken)
    {
        profile.ProfileVersion++;
        return _providerProfileStore.SaveChangesAsync(cancellationToken);
    }

    private async Task<ProviderProfileResponse> SaveAndMapAsync(
        ProviderProfile profile,
        CancellationToken cancellationToken)
    {
        await SaveAsync(profile, cancellationToken);
        var savedProfile = await GetRequiredOwnProfileAsync(profile.UserId, cancellationToken);
        return ProviderProfileMapper.ToResponse(savedProfile);
    }

    private async Task<GeocodeMatch> ResolveCoordinatesAsync(
        ProviderProfile? existingProfile,
        PostalAddressValues postalAddress,
        CancellationToken cancellationToken)
    {
        var displayAddress = postalAddress.DisplayAddress;
        if (existingProfile is not null
            && GeocodeMatchRules.CanReuseCoordinates(
                existingProfile.Address,
                displayAddress,
                existingProfile.GeocodePrecision))
        {
            return ToStoredMatch(
                existingProfile.Latitude,
                existingProfile.Longitude,
                existingProfile.GeocodePrecision,
                existingProfile);
        }

        if (existingProfile?.Revision is { } revision
            && GeocodeMatchRules.CanReuseCoordinates(
                revision.Address,
                displayAddress,
                revision.GeocodePrecision))
        {
            return ToStoredMatch(
                revision.Latitude,
                revision.Longitude,
                revision.GeocodePrecision,
                revision);
        }

        return await PostalAddressGeocoder.GeocodeAsync(_geocodingService, postalAddress, cancellationToken);
    }

    private static GeocodeMatch ToStoredMatch(
        decimal latitude,
        decimal longitude,
        string precision,
        IPostalAddress address)
    {
        return new GeocodeMatch(
            latitude,
            longitude,
            "place",
            precision,
            30,
            address.City,
            address.State,
            address.PinCode,
            address.Area,
            address.Address);
    }

    private static bool HasReviewedDetailsChanged(
        ProviderProfile profile,
        UpdateProviderProfileRequest request,
        PostalAddressValues postalAddress)
    {
        return !ProviderRevisionRules.IsSameText(profile.BusinessName, request.BusinessName)
            || !ProviderRevisionRules.IsSameText(profile.Address, postalAddress.DisplayAddress);
    }

    private static void ApplyProfileChanges(
        ProviderProfile profile,
        UpdateProviderProfileRequest request,
        PostalAddressValues postalAddress,
        GeocodeMatch coordinates)
    {
        profile.BusinessName = request.BusinessName.Trim();
        PostalAddressRules.Apply(profile, postalAddress);
        ApplyCoordinates(profile, coordinates);
        ApplyUnreviewedChanges(profile, request);
    }

    private static void ApplyCoordinates(ProviderProfile profile, GeocodeMatch coordinates)
    {
        profile.Latitude = coordinates.Latitude;
        profile.Longitude = coordinates.Longitude;
        profile.GeocodePrecision = GeocodeMatchRules.NormalizePrecision(coordinates.Precision);
    }

    private static void ApplyCoordinates(ProviderProfileRevision revision, GeocodeMatch coordinates)
    {
        revision.Latitude = coordinates.Latitude;
        revision.Longitude = coordinates.Longitude;
        revision.GeocodePrecision = GeocodeMatchRules.NormalizePrecision(coordinates.Precision);
    }

    private static void ApplyUnreviewedChanges(ProviderProfile profile, UpdateProviderProfileRequest request)
    {
        profile.Description = request.Description.Trim();
        profile.ServiceRadiusKm = request.ServiceRadiusKm;
        profile.IsAvailable = request.IsAvailable;
    }

    private void ApplyVerifiedProfileChanges(
        ProviderProfile profile,
        UpdateProviderProfileRequest request,
        PostalAddressValues postalAddress,
        GeocodeMatch coordinates)
    {
        ApplyUnreviewedChanges(profile, request);

        var businessName = request.BusinessName.Trim();
        var shownBusinessName = profile.Revision?.BusinessName ?? profile.BusinessName;
        var shownAddress = profile.Revision?.Address ?? profile.Address;

        if (ProviderRevisionRules.IsSameText(profile.BusinessName, businessName))
        {
            profile.BusinessName = businessName;
        }

        if (ProviderRevisionRules.IsSameText(profile.Address, postalAddress.DisplayAddress))
        {
            PostalAddressRules.Apply(profile, postalAddress);
            ApplyCoordinates(profile, coordinates);
        }

        if (profile.Revision is null && !HasReviewedDetailsChanged(profile, request, postalAddress))
        {
            return;
        }

        var revision = ProviderRevisionRules.GetOrCreateRevision(profile);
        revision.BusinessName = businessName;
        PostalAddressRules.Apply(revision, postalAddress);
        ApplyCoordinates(revision, coordinates);

        if (!ProviderRevisionRules.IsSameText(shownBusinessName, businessName)
            || !ProviderRevisionRules.IsSameText(shownAddress, postalAddress.DisplayAddress))
        {
            _revisionEditor.Settle(profile);
        }
    }

    private static void WithdrawPendingSubmission(ProviderProfile profile)
    {
        if (profile.VerificationStatus == VerificationStatus.PendingVerification)
        {
            profile.VerificationStatus = VerificationStatus.Draft;
        }
    }

    private void StoreIdentity(ProviderProfile profile, IdentityDetails identity)
    {
        if (IsVerified(profile))
        {
            var revision = ProviderRevisionRules.GetOrCreateRevision(profile);
            revision.IdentityDocumentType = identity.Type;
            revision.IdentityDocumentNumber = identity.Number;
            revision.IdentityDocumentFileName = identity.FileName;
            revision.IdentityDocumentContentType = identity.ContentType;
            revision.IdentityDocumentStoredName = identity.StoredName;
            _revisionEditor.Settle(profile);
            return;
        }

        profile.IdentityDocumentType = identity.Type;
        profile.IdentityDocumentNumber = identity.Number;
        profile.IdentityDocumentFileName = identity.FileName;
        profile.IdentityDocumentContentType = identity.ContentType;
        profile.IdentityDocumentStoredName = identity.StoredName;
        WithdrawPendingSubmission(profile);
    }

    private static IdentityDetails LiveIdentity(ProviderProfile profile) =>
        new(
            profile.IdentityDocumentType,
            profile.IdentityDocumentNumber,
            profile.IdentityDocumentFileName,
            profile.IdentityDocumentContentType,
            profile.IdentityDocumentStoredName);

    private static IdentityDetails CurrentIdentity(ProviderProfile profile) =>
        profile.Revision is { } revision
            ? new IdentityDetails(
                revision.IdentityDocumentType,
                revision.IdentityDocumentNumber,
                revision.IdentityDocumentFileName,
                revision.IdentityDocumentContentType,
                revision.IdentityDocumentStoredName)
            : LiveIdentity(profile);

    private static void ValidateProfile(UpdateProviderProfileRequest request)
    {
        EnsureRequiredText(request.BusinessName, ProviderProfile.BusinessNameMaxLength, "Business name");
        EnsureRequiredText(request.Description, ProviderProfile.DescriptionMaxLength, "Description");
        PostalAddressRules.Normalize(request.Address);

        if (request.ServiceRadiusKm <= 0)
        {
            throw new RequestValidationException("Service radius must be greater than zero.");
        }

        if (request.ServiceRadiusKm > ProviderProfile.ServiceRadiusMaxKm)
        {
            throw new RequestValidationException(
                $"Service radius must be {ProviderProfile.ServiceRadiusMaxKm} km or less.");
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

        EnsureExperienceIsValid(request.ExperienceYears);
        return request.ServiceIds;
    }

    private static void EnsureExperienceIsValid(int experienceYears)
    {
        if (experienceYears < 0)
        {
            throw new RequestValidationException("Experience years cannot be negative.");
        }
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

        var isAlreadyOffered = profile.OfferedServices.Any(offeredService => offeredService.ServiceId == catalogueService.Id)
            || profile.Revision?.Services.Any(service => service.ServiceId == catalogueService.Id) == true;
        if (isAlreadyOffered)
        {
            throw new RequestValidationException("This service is already on the provider profile.");
        }
    }

    private static void EnsureServiceCanBeRemoved(ProviderProfile profile, ProviderService offeredService)
    {
        var mustKeepOneService = profile.VerificationStatus is VerificationStatus.Verified
            or VerificationStatus.PendingVerification;
        var hasOtherService = profile.OfferedServices.Any(service => service.IsActive && service.Id != offeredService.Id);

        if (mustKeepOneService && !hasOtherService)
        {
            throw new RequestValidationException("Keep at least one service on your profile.");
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

    private static int? CurrentExperience(ProviderProfile profile, int categoryId)
    {
        return profile.Revision?.Categories.FirstOrDefault(item => item.CategoryId == categoryId)?.ExperienceYears
            ?? profile.CategoryExperiences.FirstOrDefault(item => item.CategoryId == categoryId)?.ExperienceYears;
    }

    private void RemoveCategoryExperienceIfUnused(ProviderProfile profile, int categoryId)
    {
        var stillOffersCategory = profile.OfferedServices.Any(offeredService =>
            offeredService.IsActive && offeredService.Service.CategoryId == categoryId);

        if (stillOffersCategory)
        {
            return;
        }

        var categoryExperience = profile.CategoryExperiences
            .FirstOrDefault(experience => experience.CategoryId == categoryId);
        if (categoryExperience is not null)
        {
            _providerProfileStore.RemoveCategoryExperience(categoryExperience);
            profile.CategoryExperiences.Remove(categoryExperience);
        }
    }

    private void UpdateStagedCategoryAfterRemoval(
        ProviderProfile profile,
        ServiceCategory category,
        int? experienceYears)
    {
        if (profile.Revision is not { } revision || ProviderRevisionRules.IsApprovedCategory(profile, category.Id))
        {
            return;
        }

        var hasStagedServices = ProviderRevisionRules.ActiveServices(revision)
            .Any(service => service.Service.CategoryId == category.Id);
        var hasStagedExperience = revision.Categories.Any(item => item.CategoryId == category.Id);
        if (!hasStagedServices && !hasStagedExperience)
        {
            return;
        }

        if (hasStagedServices)
        {
            _revisionEditor.SetExperience(profile, category, experienceYears ?? 0);
        }
        else
        {
            _revisionEditor.PruneUnusedCategory(profile, category.Id);
        }

        _revisionEditor.Settle(profile);
    }

    private async Task PublishAcceptedServicesAsync(ProviderProfile profile, CancellationToken cancellationToken)
    {
        if (profile.Revision is not { RateCardAcceptedAtUtc: not null } revision)
        {
            return;
        }

        var readyServices = ProviderRevisionRules.ActiveServices(revision)
            .Where(service => !ProviderRevisionRules.NeedsReview(profile, revision, service))
            .ToArray();
        await _revisionEditor.PublishAsync(profile, readyServices, cancellationToken);

        if (ProviderRevisionRules.IsEmpty(profile, revision))
        {
            _providerProfileStore.RemoveRevision(revision);
        }
    }

    private static void EnsureProfileCanBeSubmitted(ProviderProfile profile)
    {
        if (profile.VerificationStatus == VerificationStatus.PendingVerification && profile.Revision is null)
        {
            throw new RequestValidationException("This profile is already pending verification.");
        }

        if (profile.VerificationStatus == VerificationStatus.Verified)
        {
            if (profile.Revision is not { } revision || !ProviderRevisionRules.RequiresReview(profile, revision))
            {
                throw new RequestValidationException("This profile is already verified.");
            }

            if (revision.Status == VerificationStatus.PendingVerification)
            {
                throw new RequestValidationException("These changes are already waiting for review.");
            }
        }

        if (profile.VerificationStatus == VerificationStatus.Suspended)
        {
            throw new RequestValidationException("A suspended profile cannot be submitted for verification.");
        }

        ProviderVerificationRules.EnsureSubmissionRequirements(profile);
    }

    private static bool IsVerified(ProviderProfile profile) =>
        profile.VerificationStatus == VerificationStatus.Verified;

    private sealed record IdentityDetails(
        IdentityDocumentType? Type,
        string? Number,
        string? FileName,
        string? ContentType,
        string? StoredName);
}
