using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartService.Application.Account.Dtos;
using SmartService.Application.Auth.Dtos;
using SmartService.Domain.Identity;
using SmartService.Tests.Auth;

namespace SmartService.Tests.Account;

public sealed class AccountProfileApiTests : IClassFixture<SmartServiceApiFactory>
{
    private const string ProfilePath = "/api/account/profile";
    private const string Password = "P@55word12345";

    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AccountProfileApiTests(SmartServiceApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Profile_ReturnsUnauthorized_WhenTokenIsMissing()
    {
        var getResponse = await _client.GetAsync(ProfilePath);
        var putResponse = await _client.PutAsJsonAsync(ProfilePath, new UpdateAccountProfileRequest("Someone"));

        Assert.Equal(HttpStatusCode.Unauthorized, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, putResponse.StatusCode);
    }

    [Theory]
    [InlineData("admin@company.com", "9000000001")]
    [InlineData("provider@company.com", "9000000002")]
    [InlineData("customer@company.com", "9000000003")]
    public async Task GetProfile_ReturnsOwnDetails_ForEveryRole(string email, string mobileNumber)
    {
        var auth = await AuthenticateAsync("/api/auth/login", new LoginRequest(email, Password));

        var profile = await GetProfileAsync(auth.Token);

        Assert.Equal(auth.FullName, profile.FullName);
        Assert.Equal(email, profile.Email);
        Assert.Equal(mobileNumber, profile.MobileNumber);
    }

    [Theory]
    [InlineData(UserRoleNames.Customer)]
    [InlineData(UserRoleNames.Provider)]
    public async Task UpdateProfile_ChangesOnlyTheTrimmedName(string role)
    {
        var email = $"profile-{role.ToLowerInvariant()}@example.com";
        var auth = await AuthenticateAsync(
            "/api/auth/register",
            new RegisterRequest("Old Name", email, "9876543210", Password, role));

        var response = await SendAsync(HttpMethod.Put, ProfilePath, auth.Token, new
        {
            fullName = "  New Name  ",
            email = "changed@example.com",
            mobileNumber = "1111111111"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AccountProfileResponse>(JsonOptions);
        var expected = new AccountProfileResponse("New Name", email, "9876543210");
        Assert.Equal(expected, updated);
        Assert.Equal(expected, await GetProfileAsync(auth.Token));

        var meResponse = await SendAsync(HttpMethod.Get, "/api/auth/me", auth.Token);
        var currentUser = await meResponse.Content.ReadFromJsonAsync<CurrentUserResponse>(JsonOptions);
        Assert.Equal("New Name", currentUser?.FullName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UpdateProfile_ReturnsBadRequest_WhenNameIsBlank(string? fullName)
    {
        var auth = await AuthenticateAsync("/api/auth/login", new LoginRequest("customer@company.com", Password));

        var response = await SendAsync(HttpMethod.Put, ProfilePath, auth.Token, new UpdateAccountProfileRequest(fullName));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Full name is required.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UpdateProfile_ReturnsBadRequest_WhenNameIsTooLong()
    {
        var auth = await AuthenticateAsync("/api/auth/login", new LoginRequest("customer@company.com", Password));
        var tooLong = new string('a', UserConstraints.FullNameMaxLength + 1);

        var response = await SendAsync(HttpMethod.Put, ProfilePath, auth.Token, new UpdateAccountProfileRequest(tooLong));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(auth.FullName, (await GetProfileAsync(auth.Token)).FullName);
    }

    private async Task<AuthResponse> AuthenticateAsync<T>(string path, T body)
    {
        var response = await _client.PostAsJsonAsync(path, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);
        return payload;
    }

    private async Task<AccountProfileResponse> GetProfileAsync(string token)
    {
        var response = await SendAsync(HttpMethod.Get, ProfilePath, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<AccountProfileResponse>(JsonOptions);
        Assert.NotNull(profile);
        return profile;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await _client.SendAsync(request);
    }
}
