using SmartService.Application.Account;
using SmartService.Application.Account.Dtos;
using SmartService.Application.Addresses;
using SmartService.Application.Catalogue;
using SmartService.Application.Common;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Tests.Addresses;

namespace SmartService.Tests.Providers;

public sealed class ProviderProfileServiceTests
{
    private static readonly byte[] PdfBytes = "%PDF-1.1 demo identity"u8.ToArray();

    private readonly FakeProviderProfileStore _profileStore = new();
    private readonly FakeCatalogueStore _catalogueStore = new();
    private readonly FakeGeocodingService _geocodingService = new();
    private readonly FakeIdentityDocumentStore _identityDocumentStore = new();
    private readonly FakeAccountProfileStore _accountStore = new();
    private readonly ProviderProfileService _service;
    private readonly ProviderVerificationService _verificationService;

    public ProviderProfileServiceTests()
    {
        _catalogueStore.AddService(CreateCatalogueService());
        _catalogueStore.AddService(CreateCatalogueService(2, "AC Installation", 1499m));
        _catalogueStore.AddService(CreateCatalogueService(3, "Tap Leakage", 299m, categoryId: 2, categoryName: "Plumbing"));
        _service = new ProviderProfileService(
            _profileStore,
            _catalogueStore,
            _geocodingService,
            _identityDocumentStore,
            _accountStore);
        _verificationService = new ProviderVerificationService(_profileStore, _identityDocumentStore, _accountStore);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_CreatesDraftProfile()
    {
        var response = await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest(),
            CancellationToken.None);

        Assert.Equal("Draft", response.VerificationStatus);
        Assert.Equal("New Local Services", response.BusinessName);
        Assert.Equal(26.2389m, response.Latitude);
        Assert.Equal(73.0243m, response.Longitude);
        Assert.Equal(1, _geocodingService.CallCount);
        Assert.Null(response.RateCardAcceptedAtUtc);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_ReusesCoordinates_WhenAddressIsUnchanged()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);

        var updatedRequest = CreateValidProfileRequest() with { Description = "Updated household repairs." };
        var response = await _service.UpdateOwnProfileAsync("provider-1", updatedRequest, CancellationToken.None);

        Assert.Equal("Updated household repairs.", response.Description);
        Assert.Equal(1, _geocodingService.CallCount);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_Throws_WhenAddressCannotBeGeocoded()
    {
        _geocodingService.ShouldFail = true;

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None));

        Assert.Equal("We could not find that address. Check the area, city, and PIN code, then try again.", exception.Message);
    }

    [Fact]
    public async Task AddOwnServicesAsync_CopiesPublishedPrices_AndStoresCategoryExperience()
    {
        await CreateProfileWithIdentityAsync();

        var response = await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([1, 2], 5),
            CancellationToken.None);

        Assert.Equal(2, response.Services.Count);
        Assert.Contains(response.Services, service => service.ServiceName == "AC Gas Refilling" && service.CustomerPrice == 899m);
        Assert.Contains(response.Services, service => service.ServiceName == "AC Installation" && service.CustomerPrice == 1499m);
        Assert.Equal(5, Assert.Single(response.Categories).ExperienceYears);
        Assert.Null(response.RateCardAcceptedAtUtc);
        Assert.Equal(RateCardCalculator.CommissionPercent, response.CommissionPercent);
    }

    [Fact]
    public async Task AddOwnServicesAsync_Throws_WhenNoSubcategoryIsSelected()
    {
        await CreateProfileWithIdentityAsync();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.AddOwnServicesAsync(
                "provider-1",
                new AddProviderServicesRequest([], 4),
                CancellationToken.None));

        Assert.Equal("Select at least one subcategory.", exception.Message);
    }

    [Fact]
    public async Task AddOwnServicesAsync_Throws_WhenSubcategoriesSpanCategories()
    {
        await CreateProfileWithIdentityAsync();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.AddOwnServicesAsync(
                "provider-1",
                new AddProviderServicesRequest([1, 3], 4),
                CancellationToken.None));

        Assert.Equal("Select subcategories from one category at a time.", exception.Message);
    }

    [Fact]
    public async Task SubmitOwnProfileForVerificationAsync_RequiresIdentityProof()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None));

        Assert.Equal("Add identity proof before continuing.", exception.Message);
    }

    [Fact]
    public async Task SubmitOwnProfileForVerificationAsync_RequiresOfferedService()
    {
        await CreateProfileWithIdentityAsync();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None));

        Assert.Equal("Add at least one service before submitting for verification.", exception.Message);
    }

    [Fact]
    public async Task SubmitOwnProfileForVerificationAsync_RequiresAcceptedRateCard()
    {
        await CreateProfileWithIdentityAsync();
        await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([1], 4),
            CancellationToken.None);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None));

        Assert.Equal("Accept the rate card before submitting for verification.", exception.Message);
    }

    [Fact]
    public async Task AcceptOwnRateCardAsync_AllowsVerificationSubmit()
    {
        await CreateProfileWithIdentityAsync();
        await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([1], 4),
            CancellationToken.None);
        await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);

        var response = await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);

        Assert.Equal("PendingVerification", response.VerificationStatus);
        Assert.NotNull(response.RateCardAcceptedAtUtc);
    }

    [Fact]
    public async Task SubmitOwnProfileForVerificationAsync_Throws_WhenAlreadyPending()
    {
        await CreateProfileWithIdentityAsync();
        await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([1], 4),
            CancellationToken.None);
        await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);
        await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None));

        Assert.Equal("This profile is already pending verification.", exception.Message);
    }

    [Fact]
    public async Task GetOwnProfileAsync_Throws_WhenProfileDoesNotExist()
    {
        await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            _service.GetOwnProfileAsync("missing-provider", CancellationToken.None));
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_KeepsSuspendedProviderInactive()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);
        var profile = await _profileStore.FindByUserIdAsync("provider-1", CancellationToken.None);
        profile!.VerificationStatus = VerificationStatus.Suspended;
        profile.IsActive = false;

        var response = await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { Description = "Trying to come back." },
            CancellationToken.None);

        Assert.False(response.IsActive);
        Assert.Equal("Suspended", response.VerificationStatus);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_Throws_WhenBusinessNameIsTooLong()
    {
        var request = CreateValidProfileRequest() with
        {
            BusinessName = new string('a', ProviderProfile.BusinessNameMaxLength + 1)
        };

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.UpdateOwnProfileAsync("provider-1", request, CancellationToken.None));

        Assert.Equal("Business name must be 150 characters or fewer.", exception.Message);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_StagesRevision_WhenVerifiedBusinessNameChanges()
    {
        await CreateVerifiedProviderAsync();

        var response = await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { BusinessName = "Renamed Services", Description = "New description." },
            CancellationToken.None);

        Assert.Equal("Verified", response.VerificationStatus);
        Assert.Equal("New Local Services", response.BusinessName);
        Assert.Equal("New description.", response.Description);
        Assert.Equal("Renamed Services", response.Revision?.BusinessName);
        Assert.Equal("Draft", response.Revision?.Status);
        Assert.True(response.Revision?.RequiresReview);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_DropsRevision_WhenChangeIsReverted()
    {
        await CreateVerifiedProviderAsync();
        await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { BusinessName = "Renamed Services" },
            CancellationToken.None);

        var response = await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);

        Assert.Null(response.Revision);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_MovesPendingProviderBackToDraft_WhenBusinessNameChanges()
    {
        await CreatePendingProviderAsync();

        var response = await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { BusinessName = "Renamed Services" },
            CancellationToken.None);

        Assert.Equal("Draft", response.VerificationStatus);
        Assert.Null(response.Revision);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_Throws_WhenServiceRadiusIsTooLarge()
    {
        var request = CreateValidProfileRequest() with { ServiceRadiusKm = ProviderProfile.ServiceRadiusMaxKm + 1 };

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.UpdateOwnProfileAsync("provider-1", request, CancellationToken.None));

        Assert.Equal("Service radius must be 50 km or less.", exception.Message);
    }

    [Fact]
    public async Task ApprovingRevision_AppliesChangesAndRecordsHistory()
    {
        await CreateVerifiedProviderAsync();
        var staged = await StageSubmittedRevisionAsync();

        var response = await DecideAsync(staged, "Verified");

        Assert.Equal("Verified", response.VerificationStatus);
        Assert.Equal("Renamed Services", response.BusinessName);
        Assert.Null(response.Revision);
        Assert.Equal("Approved", response.VerificationHistory![0].Action);
        Assert.True(response.VerificationHistory[0].IsRevision);
    }

    [Fact]
    public async Task RejectingRevision_KeepsLiveProfileAndShowsReason()
    {
        await CreateVerifiedProviderAsync();
        var staged = await StageSubmittedRevisionAsync();

        var response = await DecideAsync(staged, "Rejected", "Business name does not match.");

        Assert.Equal("Verified", response.VerificationStatus);
        Assert.Equal("New Local Services", response.BusinessName);
        Assert.Null(response.Revision);
        Assert.Equal("Business name does not match.", response.RejectionReason);
    }

    [Fact]
    public async Task UpdateVerificationAsync_RequiresRejectionReason()
    {
        var pending = await CreatePendingProviderAsync();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => DecideAsync(pending, "Rejected"));

        Assert.Equal("Enter a reason for rejecting this provider.", exception.Message);
    }

    [Fact]
    public async Task UpdateVerificationAsync_RejectsStaleVersion()
    {
        var pending = await CreatePendingProviderAsync();
        await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { Description = "Changed meanwhile." },
            CancellationToken.None);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => DecideAsync(pending, "Verified"));
    }

    [Fact]
    public async Task UpdateVerificationAsync_RechecksSubmissionRequirements()
    {
        var pending = await CreatePendingProviderAsync();
        var profile = await _profileStore.FindByUserIdAsync("provider-1", CancellationToken.None);
        profile!.RateCardAcceptedAtUtc = null;

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => DecideAsync(pending, "Verified"));

        Assert.Equal("Accept the rate card before submitting for verification.", exception.Message);
    }

    [Fact]
    public async Task SubmitOwnProfileForVerificationAsync_MarksResubmissionAfterRejection()
    {
        var pending = await CreatePendingProviderAsync();
        Assert.False(pending.IsResubmission);
        await DecideAsync(pending, "Rejected", "Unclear document.");

        var response = await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);

        Assert.True(response.IsResubmission);
        Assert.Null(response.RejectionReason);
        Assert.NotNull(response.SubmittedAtUtc);
    }

    [Fact]
    public async Task StageOrApplyFullNameChangeAsync_HoldsNameUntilApproval()
    {
        await CreateVerifiedProviderAsync();

        var held = await _service.StageOrApplyFullNameChangeAsync("provider-1", "Old Name", "New Name", CancellationToken.None);
        var submitted = await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);
        Assert.True(held);
        Assert.Equal("New Name", submitted.Revision?.FullName);
        Assert.Equal("Old Name", _accountStore.FullName);

        var approved = await DecideAsync(submitted, "Verified");

        Assert.Equal("New Name", approved.Account?.FullName);
    }

    [Fact]
    public async Task StageOrApplyFullNameChangeAsync_WithdrawsPendingSubmission()
    {
        await CreatePendingProviderAsync();

        var held = await _service.StageOrApplyFullNameChangeAsync("provider-1", "Old Name", "New Name", CancellationToken.None);

        Assert.False(held);
        var profile = await _service.GetOwnProfileAsync("provider-1", CancellationToken.None);
        Assert.Equal("Draft", profile.VerificationStatus);
    }

    [Fact]
    public async Task UpdateOwnProfileAsync_KeepsVerifiedStatus_WhenOnlyAvailabilityChanges()
    {
        await CreateVerifiedProviderAsync();

        var response = await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { IsAvailable = false },
            CancellationToken.None);

        Assert.Equal("Verified", response.VerificationStatus);
        Assert.Null(response.Revision);
    }

    [Fact]
    public async Task UpdateOwnIdentityAsync_StagesRevisionAndKeepsApprovedFile()
    {
        await CreateVerifiedProviderAsync();

        var response = await SaveIdentityAsync("Passport", "N1234567", "passport.pdf", PdfBytes);

        Assert.Equal("Verified", response.VerificationStatus);
        Assert.Equal("Aadhaar", response.IdentityDocumentType);
        Assert.Equal("Passport", response.Revision?.IdentityDocumentType);
        Assert.True(response.Revision?.HasNewIdentityDocument);
        Assert.Equal(2, _identityDocumentStore.FileCount);

        await _service.DiscardOwnRevisionAsync("provider-1", CancellationToken.None);
        Assert.Equal(1, _identityDocumentStore.FileCount);
    }

    [Fact]
    public async Task UpdateOwnIdentityAsync_RequiresNewFile_WhenDocumentTypeChanges()
    {
        await CreateProfileWithIdentityAsync();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.UpdateOwnIdentityAsync(
                "provider-1",
                new UpdateProviderIdentityRequest("Passport", "N1234567", null, null, null),
                CancellationToken.None));

        Assert.Equal("Upload a new scan or photo when you change the document type.", exception.Message);
    }

    [Fact]
    public async Task AddOwnServicesAsync_PublishesApprovedCategoryService_AfterRateCardAcceptance()
    {
        await CreateVerifiedProviderAsync();

        var staged = await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([2], 4),
            CancellationToken.None);

        Assert.Single(staged.Services);
        Assert.False(staged.Revision?.RequiresReview);
        Assert.Single(staged.Revision!.Services);

        var accepted = await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);

        Assert.Equal(2, accepted.Services.Count);
        Assert.Null(accepted.Revision);
    }

    [Fact]
    public async Task AddOwnServicesAsync_RequiresReview_ForNewCategory()
    {
        await CreateVerifiedProviderAsync();
        await _service.AddOwnServicesAsync("provider-1", new AddProviderServicesRequest([3], 2), CancellationToken.None);

        var accepted = await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);
        Assert.Single(accepted.Services);
        Assert.True(accepted.Revision?.RequiresReview);

        var submitted = await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);
        var approved = await DecideAsync(submitted, "Verified");

        Assert.Equal(2, approved.Services.Count);
        Assert.Contains(approved.Categories, category => category.CategoryId == 2 && category.ExperienceYears == 2);
    }

    [Fact]
    public async Task UpdateOwnExperienceAsync_StagesRevision_ForVerifiedProvider()
    {
        await CreateVerifiedProviderAsync();

        var response = await _service.UpdateOwnExperienceAsync(
            "provider-1",
            1,
            new UpdateProviderExperienceRequest(7),
            CancellationToken.None);

        Assert.Equal(4, Assert.Single(response.Categories).ExperienceYears);
        Assert.Equal(7, Assert.Single(response.Revision!.Categories).ExperienceYears);
    }

    [Fact]
    public async Task RemoveOwnServiceAsync_KeepsRateCardAcceptance()
    {
        await CreateProfileWithIdentityAsync();
        var profile = await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([1, 2], 4),
            CancellationToken.None);
        await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);

        var response = await _service.RemoveOwnServiceAsync("provider-1", profile.Services[0].Id, CancellationToken.None);

        Assert.Single(response.Services);
        Assert.NotNull(response.RateCardAcceptedAtUtc);
    }

    [Fact]
    public async Task RemoveOwnServiceAsync_RejectsLastService_OfVerifiedProvider()
    {
        await CreateVerifiedProviderAsync();
        var profile = await _service.GetOwnProfileAsync("provider-1", CancellationToken.None);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            _service.RemoveOwnServiceAsync("provider-1", profile.Services[0].Id, CancellationToken.None));

        Assert.Equal("Keep at least one service on your profile.", exception.Message);
    }

    [Fact]
    public async Task RemoveOwnPendingServiceAsync_DropsEmptyRevision()
    {
        await CreateVerifiedProviderAsync();
        await _service.AddOwnServicesAsync("provider-1", new AddProviderServicesRequest([3], 2), CancellationToken.None);

        var response = await _service.RemoveOwnPendingServiceAsync("provider-1", 3, CancellationToken.None);

        Assert.Null(response.Revision);
    }

    [Fact]
    public async Task UpdateOwnIdentityAsync_RejectsFileWhoseBytesDoNotMatchItsExtension()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            SaveIdentityAsync("Aadhaar", "999988887777", "renamed.pdf", "MZ not a pdf"u8.ToArray()));

        Assert.Equal("Upload a JPG, PNG, or PDF identity document.", exception.Message);
    }

    [Fact]
    public async Task UpdateOwnIdentityAsync_StoresContentTypeDetectedFromFileBytes()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);
        byte[] pngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        await SaveIdentityAsync("Aadhaar", "999988887777", "aadhaar.png", pngBytes);

        var profile = await _profileStore.FindByUserIdAsync("provider-1", CancellationToken.None);
        Assert.Equal("image/png", profile!.IdentityDocumentContentType);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("7")]
    [InlineData("Aadhaar,Passport")]
    public async Task UpdateOwnIdentityAsync_RejectsDocumentTypesThatAreNotNamedValues(string documentType)
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            SaveIdentityAsync(documentType, "999988887777", "aadhaar.pdf", PdfBytes));

        Assert.Equal("Select Aadhaar, passport, or driving licence.", exception.Message);
    }

    private async Task CreateProfileWithIdentityAsync()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);
        var response = await SaveIdentityAsync("Aadhaar", "999988887777", "aadhaar.pdf", PdfBytes);

        Assert.Equal("Aadhaar", response.IdentityDocumentType);
        Assert.Equal("999988887777", response.IdentityDocumentNumber);
        Assert.Equal("aadhaar.pdf", response.IdentityDocumentFileName);
    }

    private async Task CreateVerifiedProviderAsync()
    {
        await CreateProfileWithIdentityAsync();
        await _service.AddOwnServicesAsync(
            "provider-1",
            new AddProviderServicesRequest([1], 4),
            CancellationToken.None);
        await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);
        var profile = await _profileStore.FindByUserIdAsync("provider-1", CancellationToken.None);
        profile!.VerificationStatus = VerificationStatus.Verified;
    }

    private async Task<ProviderProfileResponse> CreatePendingProviderAsync()
    {
        await CreateProfileWithIdentityAsync();
        await _service.AddOwnServicesAsync("provider-1", new AddProviderServicesRequest([1], 4), CancellationToken.None);
        await _service.AcceptOwnRateCardAsync("provider-1", CancellationToken.None);
        return await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);
    }

    private async Task<ProviderProfileResponse> StageSubmittedRevisionAsync()
    {
        await _service.UpdateOwnProfileAsync(
            "provider-1",
            CreateValidProfileRequest() with { BusinessName = "Renamed Services" },
            CancellationToken.None);
        return await _service.SubmitOwnProfileForVerificationAsync("provider-1", CancellationToken.None);
    }

    private Task<ProviderProfileResponse> DecideAsync(ProviderProfileResponse profile, string status, string? reason = null)
    {
        return _verificationService.UpdateVerificationAsync(
            profile.Id,
            "admin-1",
            new UpdateProviderVerificationRequest(status, profile.ProfileVersion, reason),
            CancellationToken.None);
    }

    private async Task<ProviderProfileResponse> SaveIdentityAsync(
        string documentType,
        string documentNumber,
        string fileName,
        byte[] fileBytes)
    {
        await using var content = new MemoryStream(fileBytes);
        return await _service.UpdateOwnIdentityAsync(
            "provider-1",
            new UpdateProviderIdentityRequest(
                documentType,
                documentNumber,
                fileName,
                content,
                content.Length),
            CancellationToken.None);
    }

    private static UpdateProviderProfileRequest CreateValidProfileRequest()
    {
        return new UpdateProviderProfileRequest(
            "New Local Services",
            "Household repairs in the nearby area.",
            TestAddresses.Ratanada,
            12,
            true);
    }

    private static Service CreateCatalogueService(
        int id = 1,
        string name = "AC Gas Refilling",
        decimal customerPrice = 899m,
        int categoryId = 1,
        string categoryName = "AC Repair")
    {
        var category = new ServiceCategory { Id = categoryId, Name = categoryName, IsActive = true };
        return new Service
        {
            Id = id,
            CategoryId = categoryId,
            Name = name,
            CustomerPrice = customerPrice,
            IsActive = true,
            Category = category
        };
    }

    private sealed class FakeCatalogueStore : ICatalogueStore
    {
        private readonly List<Service> _services = [];

        public void AddService(Service service) => _services.Add(service);

        public Task<IReadOnlyList<ServiceCategory>> GetCategoriesAsync(bool activeOnly, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ServiceCategory>>([]);

        public Task<IReadOnlyList<Service>> GetServicesAsync(bool activeOnly, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Service>>(_services);

        public Task<ServiceCategory?> FindCategoryByIdAsync(int categoryId, CancellationToken cancellationToken)
            => Task.FromResult<ServiceCategory?>(null);

        public Task<Service?> FindServiceByIdAsync(int serviceId, CancellationToken cancellationToken)
            => Task.FromResult(_services.FirstOrDefault(service => service.Id == serviceId));

        public Task<IReadOnlyList<ProviderService>> GetActiveOffersOfServiceAsync(
            int serviceId,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ProviderService>>([]);

        public Task<bool> CategoryNameExistsAsync(string name, CancellationToken cancellationToken)
            => Task.FromResult(false);

        public Task<bool> ServiceNameExistsAsync(
            int categoryId,
            string name,
            CancellationToken cancellationToken,
            int? excludingServiceId = null)
            => Task.FromResult(false);

        public Task AddCategoryAsync(ServiceCategory category, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task AddServiceAsync(Service service, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task SaveChangesAsync(CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class FakeProviderProfileStore : IProviderProfileStore
    {
        private readonly List<ProviderProfile> _profiles = [];
        private int _nextProfileId = 1;
        private int _nextOfferedServiceId = 1;
        private int _nextCategoryExperienceId = 1;

        public Task<ProviderProfile?> FindByUserIdAsync(string userId, CancellationToken cancellationToken)
            => Task.FromResult(_profiles.FirstOrDefault(profile => profile.UserId == userId));

        public Task<ProviderProfile?> FindByIdAsync(int providerId, CancellationToken cancellationToken)
            => Task.FromResult(_profiles.FirstOrDefault(profile => profile.Id == providerId));

        public Task<IReadOnlyList<ProviderProfile>> ListAsync(
            VerificationStatus? verificationStatus,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ProviderProfile>>(_profiles);

        public Task AddAsync(ProviderProfile profile, CancellationToken cancellationToken)
        {
            profile.Id = _nextProfileId++;
            _profiles.Add(profile);
            return Task.CompletedTask;
        }

        public Task AddOfferedServiceAsync(ProviderService offeredService, CancellationToken cancellationToken)
        {
            offeredService.Id = _nextOfferedServiceId++;
            var profile = _profiles.First(item => item.Id == offeredService.ProviderId);
            profile.OfferedServices.Add(offeredService);
            return Task.CompletedTask;
        }

        public void RemoveOfferedService(ProviderService offeredService)
        {
            var profile = _profiles.First(item => item.Id == offeredService.ProviderId);
            profile.OfferedServices.Remove(offeredService);
        }

        public void RemoveCategoryExperience(ProviderCategory categoryExperience)
        {
            var profile = _profiles.First(item => item.Id == categoryExperience.ProviderId);
            profile.CategoryExperiences.Remove(categoryExperience);
        }

        public void RemoveRevision(ProviderProfileRevision revision) => revision.Provider.Revision = null;

        public void RemoveRevisionCategory(ProviderRevisionCategory category) =>
            category.Revision.Categories.Remove(category);

        public void RemoveRevisionService(ProviderRevisionService service) =>
            service.Revision.Services.Remove(service);

        public Task<IReadOnlyList<ProviderVerificationEvent>> ListVerificationHistoryAsync(
            int providerId,
            CancellationToken cancellationToken)
        {
            var profile = _profiles.First(item => item.Id == providerId);
            return Task.FromResult<IReadOnlyList<ProviderVerificationEvent>>(
                profile.VerificationHistory.Reverse().ToArray());
        }

        public Task<IStoreTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IStoreTransaction>(new FakeTransaction());

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            foreach (var profile in _profiles)
            {
                foreach (var experience in profile.CategoryExperiences.Where(item => item.Id == 0))
                {
                    experience.Id = _nextCategoryExperienceId++;
                    experience.ProviderId = profile.Id;
                }
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeIdentityDocumentStore : IIdentityDocumentStore
    {
        private readonly Dictionary<string, byte[]> _files = [];

        public int FileCount => _files.Count;

        public async Task<string> SaveAsync(
            int providerId,
            string originalFileName,
            Stream content,
            CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            var storedFileName = $"{Guid.NewGuid():N}{Path.GetExtension(originalFileName)}";
            _files[$"{providerId}:{storedFileName}"] = buffer.ToArray();
            return storedFileName;
        }

        public Task<Stream> OpenReadAsync(
            int providerId,
            string storedFileName,
            CancellationToken cancellationToken)
        {
            if (!_files.TryGetValue($"{providerId}:{storedFileName}", out var bytes))
            {
                throw new ResourceNotFoundException("The identity document was not found.");
            }

            return Task.FromResult<Stream>(new MemoryStream(bytes));
        }

        public Task DeleteAsync(
            int providerId,
            string storedFileName,
            CancellationToken cancellationToken)
        {
            _files.Remove($"{providerId}:{storedFileName}");
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTransaction : IStoreTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeAccountProfileStore : IAccountProfileStore
    {
        public string FullName { get; private set; } = "Old Name";

        public Task<AccountProfileResponse?> FindAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<AccountProfileResponse?>(new AccountProfileResponse(FullName, "user@example.com", null));

        public Task<AccountProfileResponse?> UpdateFullNameAsync(
            string userId,
            string fullName,
            CancellationToken cancellationToken)
        {
            FullName = fullName;
            return FindAsync(userId, cancellationToken);
        }

        public Task<AccountProfileResponse?> UpdateCustomerAddressAsync(
            string userId,
            SmartService.Application.Addresses.Dtos.PostalAddressResponse address,
            string displayAddress,
            CancellationToken cancellationToken) =>
            FindAsync(userId, cancellationToken);
    }

    private sealed class FakeGeocodingService : IGeocodingService
    {
        public int CallCount { get; private set; }
        public bool ShouldFail { get; set; }

        public Task<GeocodeMatch?> SearchAsync(string query, CancellationToken cancellationToken)
        {
            return SearchStructuredAsync(query, "Jodhpur", "Rajasthan", "342001", "India", cancellationToken);
        }

        public Task<GeocodeMatch?> SearchStructuredAsync(
            string? street,
            string city,
            string state,
            string pinCode,
            string country,
            CancellationToken cancellationToken)
        {
            CallCount++;
            if (ShouldFail)
            {
                throw new RequestValidationException(
                    "We could not find that address. Check the area, city, and PIN code, then try again.");
            }

            return Task.FromResult<GeocodeMatch?>(SmartService.Tests.Providers.FakeGeocodingService.CreateMatch());
        }
    }
}
