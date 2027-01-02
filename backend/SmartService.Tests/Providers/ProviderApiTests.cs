using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartService.Application.Account.Dtos;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Identity;
using SmartService.Tests.Addresses;
using SmartService.Tests.Auth;

namespace SmartService.Tests.Providers;

public sealed class ProviderApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ProviderApiTests(SmartServiceApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCatalogueServices_ReturnsSeededServices_WhenAuthenticated()
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/catalogue/services", "customer@company.com");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var services = await response.Content.ReadFromJsonAsync<CatalogueServiceResponse[]>(JsonOptions);
        Assert.NotNull(services);
        Assert.Contains(services, service => service.Name == "AC Gas Refilling" && service.CustomerPrice == 899m);
        Assert.Contains(services, service => service.Name == "AC Not Cooling" && service.CustomerPrice == 499m);
    }

    [Fact]
    public async Task GetOwnProfile_ReturnsSeededDemoProvider()
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/providers/me", "provider@company.com");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal("CoolAir Services", profile.BusinessName);
        Assert.Equal("Verified", profile.VerificationStatus);
        Assert.Equal("Aadhaar", profile.IdentityDocumentType);
        Assert.Equal("999988887777", profile.IdentityDocumentNumber);
        Assert.Equal("coolair-aadhaar.pdf", profile.IdentityDocumentFileName);
        Assert.NotEmpty(profile.Services);
        Assert.NotNull(profile.RateCardAcceptedAtUtc);
        Assert.Contains(profile.Categories, category => category.CategoryName == "AC Repair" && category.ExperienceYears == 6);
    }

    [Fact]
    public async Task GetOwnProfile_ReturnsForbidden_ForCustomer()
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/providers/me", "customer@company.com");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnProfile_CreatesDraftProfile_ForNewProvider()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);

        using var updateRequest = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/providers/me", email);
        updateRequest.Content = JsonContent.Create(CreateValidProfileRequest());
        var updateResponse = await _client.SendAsync(updateRequest);

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var profile = await updateResponse.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal("New Local Services", profile.BusinessName);
        Assert.Equal("Draft", profile.VerificationStatus);
    }

    [Fact]
    public async Task AddOwnServices_CopiesPublishedPricesForEachSubcategory()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        await CreateProfileAsync(email);
        await SaveIdentityAsync(email);
        var services = await GetCatalogueServicesAsync();
        var gasRefill = services.Single(service => service.Name == "AC Gas Refilling");
        var installation = services.Single(service => service.Name == "AC Installation");

        using var addRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/providers/me/services/batch", email);
        addRequest.Content = JsonContent.Create(new AddProviderServicesRequest([gasRefill.Id, installation.Id], 5));
        var response = await _client.SendAsync(addRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal(2, profile.Services.Count);
        Assert.Contains(profile.Services, service => service.ServiceId == gasRefill.Id && service.CustomerPrice == 899m);
        Assert.Contains(profile.Services, service => service.ServiceId == installation.Id && service.CustomerPrice == 1499m);
        Assert.Equal(5, Assert.Single(profile.Categories).ExperienceYears);
    }

    [Fact]
    public async Task AddOwnServices_RejectsUnknownCatalogueService()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        await CreateProfileAsync(email);
        await SaveIdentityAsync(email);

        using var addRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/providers/me/services/batch", email);
        addRequest.Content = JsonContent.Create(new AddProviderServicesRequest([9999], 4));
        var response = await _client.SendAsync(addRequest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SubmitVerification_RequiresAtLeastOneService()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        await CreateProfileAsync(email);

        using var submitRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/providers/me/submit-verification",
            email);
        var response = await _client.SendAsync(submitRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateCatalogueServiceWithPublishedPrice()
    {
        var categories = await GetAdminCategoriesAsync();
        var acRepair = categories.Single(category => category.Name == "AC Repair");

        using var createRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/admin/catalogue/services",
            "admin@company.com");
        createRequest.Content = JsonContent.Create(new CreateCatalogueServiceRequest(
            acRepair.Id,
            $"AC Deep Service {Guid.NewGuid():N}",
            "Deep clean indoor and outdoor units.",
            1299m));
        var response = await _client.SendAsync(createRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CatalogueServiceResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(1299m, created.CustomerPrice);
        Assert.Equal(259.80m, created.CommissionAmount);
        Assert.Equal(1039.20m, created.PartnerTakeHome);
    }

    [Fact]
    public async Task Admin_CanUpdateAndDeleteCatalogueService()
    {
        var categories = await GetAdminCategoriesAsync();
        var acRepair = categories.Single(category => category.Name == "AC Repair");
        var serviceName = $"AC Coil Clean {Guid.NewGuid():N}";

        using var createRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/admin/catalogue/services",
            "admin@company.com");
        createRequest.Content = JsonContent.Create(new CreateCatalogueServiceRequest(
            acRepair.Id,
            serviceName,
            "Clean indoor coils.",
            799m));
        var createResponse = await _client.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CatalogueServiceResponse>(JsonOptions);
        Assert.NotNull(created);

        using var updateRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"/api/admin/catalogue/services/{created.Id}",
            "admin@company.com");
        updateRequest.Content = JsonContent.Create(new UpdateCatalogueServiceRequest(
            acRepair.Id,
            serviceName,
            "Clean indoor and outdoor coils.",
            899m));
        var updateResponse = await _client.SendAsync(updateRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<CatalogueServiceResponse>(JsonOptions);
        Assert.NotNull(updated);
        Assert.Equal(899m, updated.CustomerPrice);
        Assert.Equal("Clean indoor and outdoor coils.", updated.Description);

        using var deleteRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Delete,
            $"/api/admin/catalogue/services/{created.Id}",
            "admin@company.com");
        var deleteResponse = await _client.SendAsync(deleteRequest);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var publicServices = await GetCatalogueServicesAsync();
        Assert.DoesNotContain(publicServices, service => service.Id == created.Id);
    }

    [Fact]
    public async Task Admin_CanGetProviderProfile()
    {
        var providerId = await GetDemoProviderIdAsync();
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/admin/providers/{providerId}",
            "admin@company.com");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        Assert.Equal("CoolAir Services", profile.BusinessName);
        Assert.Equal("Verified", profile.VerificationStatus);
        Assert.Equal("provider@company.com", profile.Account?.Email);
        Assert.Equal("9000000002", profile.Account?.MobileNumber);
    }

    [Fact]
    public async Task Revision_StaysLiveUntilAdminApproves()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        var pending = await CreatePendingProviderAsync(email);
        await DecideAsync(pending, "Verified");

        using var renameRequest = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/account/profile", email);
        renameRequest.Content = JsonContent.Create(new UpdateAccountProfileRequest("Renamed Provider"));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(renameRequest)).StatusCode);

        var otherCategoryService = (await GetCatalogueServicesAsync())
            .First(service => service.CategoryId != pending.Services[0].CategoryId && service.CustomerPrice > 0);
        await AddServicesAsync(email, otherCategoryService.Id);

        using var experienceRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"/api/providers/me/categories/{pending.Services[0].CategoryId}",
            email);
        experienceRequest.Content = JsonContent.Create(new UpdateProviderExperienceRequest(9));
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(experienceRequest)).StatusCode);

        using var acceptRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/providers/me/accept-rate-card", email);
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(acceptRequest)).StatusCode);

        using var submitRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/providers/me/submit-verification", email);
        var submitResponse = await _client.SendAsync(submitRequest);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        var submitted = (await submitResponse.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions))!;
        Assert.Equal("Verified", submitted.VerificationStatus);
        Assert.Equal("PendingVerification", submitted.Revision?.Status);
        Assert.Equal("Renamed Provider", submitted.Revision?.FullName);
        Assert.Single(submitted.Services);

        using var listRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "/api/admin/providers?verificationStatus=Pending",
            "admin@company.com");
        var list = await (await _client.SendAsync(listRequest)).Content
            .ReadFromJsonAsync<AdminProviderSummaryResponse[]>(JsonOptions);
        Assert.Contains(list!, provider => provider.Id == pending.Id && provider.HasPendingRevision);

        var approved = await DecideAsync(submitted, "Verified");
        Assert.Null(approved.Revision);
        Assert.Equal("Renamed Provider", approved.Account?.FullName);
        Assert.Equal(2, approved.Services.Count);
        Assert.Contains(approved.Categories, category => category.ExperienceYears == 9);
        Assert.Equal(4, approved.VerificationHistory!.Count);
    }

    [Fact]
    public async Task DiscardRevision_RemovesStagedChanges()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        var pending = await CreatePendingProviderAsync(email);
        await DecideAsync(pending, "Verified");

        using var updateRequest = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/providers/me", email);
        updateRequest.Content = JsonContent.Create(CreateValidProfileRequest() with { BusinessName = "Changed Name" });
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(updateRequest)).StatusCode);

        using var discardRequest = await CreateAuthorizedRequestAsync(HttpMethod.Delete, "/api/providers/me/revision", email);
        var response = await _client.SendAsync(discardRequest);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.Null(profile!.Revision);
        Assert.Equal("New Local Services", profile.BusinessName);
    }

    [Fact]
    public async Task UpdateVerification_ReturnsConflict_WhenProfileChanged()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        var pending = await CreatePendingProviderAsync(email);

        using var updateRequest = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/providers/me", email);
        updateRequest.Content = JsonContent.Create(CreateValidProfileRequest() with { Description = "Updated." });
        Assert.Equal(HttpStatusCode.OK, (await _client.SendAsync(updateRequest)).StatusCode);

        using var verifyRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{pending.Id}/verification",
            "admin@company.com");
        verifyRequest.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Verified", pending.ProfileVersion));
        Assert.Equal(HttpStatusCode.Conflict, (await _client.SendAsync(verifyRequest)).StatusCode);
    }

    private async Task<ProviderProfileResponse> DecideAsync(ProviderProfileResponse profile, string status)
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        request.Content = JsonContent.Create(new UpdateProviderVerificationRequest(status, profile.ProfileVersion));
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions))!;
    }

    [Fact]
    public async Task GetAdminProvider_ReturnsForbidden_ForProviderRole()
    {
        var providerId = await GetDemoProviderIdAsync();
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"/api/admin/providers/{providerId}",
            "provider@company.com");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanVerifyPendingProvider()
    {
        var profile = await CreatePendingProviderAsync();

        using var verifyRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        verifyRequest.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Verified", profile.ProfileVersion));
        var verifyResponse = await _client.SendAsync(verifyRequest);

        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        var verifiedProfile = await verifyResponse.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(verifiedProfile);
        Assert.Equal("Verified", verifiedProfile.VerificationStatus);
    }

    [Fact]
    public async Task Admin_CannotApproveDraftProvider()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        var profile = await CreateProfileAsync(email);

        using var verifyRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        verifyRequest.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Verified", profile.ProfileVersion));
        var verifyResponse = await _client.SendAsync(verifyRequest);

        Assert.Equal(HttpStatusCode.BadRequest, verifyResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotSuspendDraftProvider()
    {
        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        var profile = await CreateProfileAsync(email);

        using var suspendRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        suspendRequest.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Suspended", profile.ProfileVersion));
        var suspendResponse = await _client.SendAsync(suspendRequest);

        Assert.Equal(HttpStatusCode.BadRequest, suspendResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CanSuspendVerifiedProvider()
    {
        var profile = await CreatePendingProviderAsync();

        using var verifyRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        verifyRequest.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Verified", profile.ProfileVersion));
        var verifyResponse = await _client.SendAsync(verifyRequest);
        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);

        using var suspendRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        suspendRequest.Content = JsonContent.Create(
            new UpdateProviderVerificationRequest("Suspended", profile.ProfileVersion + 1));
        var suspendResponse = await _client.SendAsync(suspendRequest);

        Assert.Equal(HttpStatusCode.OK, suspendResponse.StatusCode);
        var suspendedProfile = await suspendResponse.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(suspendedProfile);
        Assert.Equal("Suspended", suspendedProfile.VerificationStatus);
        Assert.False(suspendedProfile.IsActive);
    }

    [Fact]
    public async Task Admin_CannotApproveRejectedProvider()
    {
        var profile = await CreatePendingProviderAsync();

        using var rejectRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        rejectRequest.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Rejected", profile.ProfileVersion, "Unclear document."));
        var rejectResponse = await _client.SendAsync(rejectRequest);
        Assert.Equal(HttpStatusCode.OK, rejectResponse.StatusCode);

        using var verifyRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        verifyRequest.Content = JsonContent.Create(
            new UpdateProviderVerificationRequest("Verified", profile.ProfileVersion + 1));
        var verifyResponse = await _client.SendAsync(verifyRequest);

        Assert.Equal(HttpStatusCode.BadRequest, verifyResponse.StatusCode);
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("PendingVerification")]
    [InlineData("0")]
    [InlineData("99")]
    public async Task Admin_CannotSetStatusOutsideVerifiedRejectedSuspended(string status)
    {
        var profile = await CreatePendingProviderAsync();

        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            $"/api/admin/providers/{profile.Id}/verification",
            "admin@company.com");
        request.Content = JsonContent.Create(new UpdateProviderVerificationRequest(status, profile.ProfileVersion));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_DeletingCatalogueService_RemovesItFromProviderProfiles()
    {
        var categories = await GetAdminCategoriesAsync();
        var acRepair = categories.Single(category => category.Name == "AC Repair");
        using var createRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/admin/catalogue/services",
            "admin@company.com");
        createRequest.Content = JsonContent.Create(new CreateCatalogueServiceRequest(
            acRepair.Id,
            $"AC Duct Clean {Guid.NewGuid():N}",
            "Clean the ducts.",
            699m));
        var createResponse = await _client.SendAsync(createRequest);
        var created = await createResponse.Content.ReadFromJsonAsync<CatalogueServiceResponse>(JsonOptions);
        Assert.NotNull(created);

        var email = $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        await CreateProfileAsync(email);
        await SaveIdentityAsync(email);
        await AddServicesAsync(email, created.Id);

        using var deleteRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Delete,
            $"/api/admin/catalogue/services/{created.Id}",
            "admin@company.com");
        var deleteResponse = await _client.SendAsync(deleteRequest);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var profile = await GetOwnProfileAsync(email);
        Assert.DoesNotContain(profile.Services, service => service.ServiceId == created.Id);
    }

    [Fact]
    public async Task VerifyProvider_ReturnsForbidden_ForProviderRole()
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Patch,
            "/api/admin/providers/1/verification",
            "provider@company.com");
        request.Content = JsonContent.Create(new UpdateProviderVerificationRequest("Verified"));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetOwnProfile_ReturnsUnauthorized_WhenTokenIsMissing()
    {
        var response = await _client.GetAsync("/api/providers/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task RegisterProviderAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("New Provider", email, "9876543210", "P@55word12345", UserRoleNames.Provider));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<ProviderProfileResponse> CreateProfileAsync(string email)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/providers/me", email);
        request.Content = JsonContent.Create(CreateValidProfileRequest());
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        return profile;
    }

    private async Task<ProviderProfileResponse> CreatePendingProviderAsync(string? email = null)
    {
        email ??= $"provider-{Guid.NewGuid():N}@example.com";
        await RegisterProviderAsync(email);
        var profile = await CreateProfileAsync(email);
        await SaveIdentityAsync(email);
        var serviceId = await GetFirstCatalogueServiceIdAsync();
        await AddServicesAsync(email, serviceId);

        using var acceptRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/providers/me/accept-rate-card",
            email);
        var acceptResponse = await _client.SendAsync(acceptRequest);
        Assert.Equal(HttpStatusCode.OK, acceptResponse.StatusCode);

        using var submitRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "/api/providers/me/submit-verification",
            email);
        var submitResponse = await _client.SendAsync(submitRequest);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        var submittedProfile = await submitResponse.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(submittedProfile);
        return submittedProfile;
    }

    private async Task AddServicesAsync(string email, params int[] serviceIds)
    {
        using var addRequest = await CreateAuthorizedRequestAsync(HttpMethod.Post, "/api/providers/me/services/batch", email);
        addRequest.Content = JsonContent.Create(new AddProviderServicesRequest(serviceIds, 3));
        var addResponse = await _client.SendAsync(addRequest);
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
    }

    private async Task<ProviderProfileResponse> GetOwnProfileAsync(string email)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/providers/me", email);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var profile = await response.Content.ReadFromJsonAsync<ProviderProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        return profile;
    }

    private async Task SaveIdentityAsync(string email)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Put, "/api/providers/me/identity", email);
        var content = new MultipartFormDataContent
        {
            { new StringContent("Aadhaar"), "documentType" },
            { new StringContent("999988887777"), "documentNumber" }
        };
        var fileContent = new ByteArrayContent("%PDF-1.1 demo identity"u8.ToArray());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "aadhaar.pdf");
        request.Content = content;

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<int> GetDemoProviderIdAsync()
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/admin/providers", "admin@company.com");
        var response = await _client.SendAsync(request);
        var providers = await response.Content.ReadFromJsonAsync<AdminProviderSummaryResponse[]>(JsonOptions);
        Assert.NotNull(providers);
        var demoProvider = providers.Single(provider => provider.BusinessName == "CoolAir Services");
        return demoProvider.Id;
    }

    private async Task<int> GetFirstCatalogueServiceIdAsync()
    {
        var services = await GetCatalogueServicesAsync();
        return services[0].Id;
    }

    private async Task<IReadOnlyList<CatalogueServiceResponse>> GetCatalogueServicesAsync()
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, "/api/catalogue/services", "customer@company.com");
        var response = await _client.SendAsync(request);
        var services = await response.Content.ReadFromJsonAsync<CatalogueServiceResponse[]>(JsonOptions);
        Assert.NotNull(services);
        Assert.NotEmpty(services);
        return services;
    }

    private async Task<IReadOnlyList<ServiceCategoryResponse>> GetAdminCategoriesAsync()
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "/api/admin/catalogue/categories",
            "admin@company.com");
        var response = await _client.SendAsync(request);
        var categories = await response.Content.ReadFromJsonAsync<ServiceCategoryResponse[]>(JsonOptions);
        Assert.NotNull(categories);
        return categories;
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(HttpMethod method, string path, string email)
    {
        var token = await LoginAsync(email);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<string> LoginAsync(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "P@55word12345"));
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);
        return payload.Token;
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
}
