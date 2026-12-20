using SmartService.Application.Catalogue;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Tests.Providers;

public sealed class ProviderProfileServiceTests
{
    private readonly FakeProviderProfileStore _profileStore = new();
    private readonly FakeCatalogueStore _catalogueStore = new();
    private readonly FakeGeocodingService _geocodingService = new();
    private readonly FakeIdentityDocumentStore _identityDocumentStore = new();
    private readonly ProviderProfileService _service;

    public ProviderProfileServiceTests()
    {
        _catalogueStore.AddService(CreateCatalogueService());
        _catalogueStore.AddService(CreateCatalogueService(2, "AC Installation", 1499m));
        _catalogueStore.AddService(CreateCatalogueService(3, "Tap Leakage", 299m, categoryId: 2, categoryName: "Plumbing"));
        _service = new ProviderProfileService(
            _profileStore,
            _catalogueStore,
            _geocodingService,
            _identityDocumentStore);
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

        Assert.Equal("We could not find that address. Add a locality or city and try again.", exception.Message);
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
    public async Task GetOwnProfileAsync_Throws_WhenProfileDoesNotExist()
    {
        await Assert.ThrowsAsync<ResourceNotFoundException>(() =>
            _service.GetOwnProfileAsync("missing-provider", CancellationToken.None));
    }

    private async Task CreateProfileWithIdentityAsync()
    {
        await _service.UpdateOwnProfileAsync("provider-1", CreateValidProfileRequest(), CancellationToken.None);
        await using var content = new MemoryStream("demo-id"u8.ToArray());
        var response = await _service.UpdateOwnIdentityAsync(
            "provider-1",
            new UpdateProviderIdentityRequest(
                "Aadhaar",
                "999988887777",
                "aadhaar.pdf",
                "application/pdf",
                content,
                content.Length),
            CancellationToken.None);

        Assert.Equal("Aadhaar", response.IdentityDocumentType);
        Assert.Equal("999988887777", response.IdentityDocumentNumber);
        Assert.Equal("aadhaar.pdf", response.IdentityDocumentFileName);
    }

    private static UpdateProviderProfileRequest CreateValidProfileRequest()
    {
        return new UpdateProviderProfileRequest(
            "New Local Services",
            "Household repairs in the nearby area.",
            "Ratanada, Jodhpur",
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

    private sealed class FakeGeocodingService : IGeocodingService
    {
        public int CallCount { get; private set; }
        public bool ShouldFail { get; set; }

        public Task<GeoCoordinate> GeocodeAsync(string address, CancellationToken cancellationToken)
        {
            CallCount++;
            if (ShouldFail)
            {
                throw new RequestValidationException(
                    "We could not find that address. Add a locality or city and try again.");
            }

            return Task.FromResult(new GeoCoordinate(26.2389m, 73.0243m));
        }
    }
}
