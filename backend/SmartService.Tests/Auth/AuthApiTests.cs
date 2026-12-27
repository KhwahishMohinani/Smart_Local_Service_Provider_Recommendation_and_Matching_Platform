using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmartService.Application.Auth;
using SmartService.Application.Auth.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.Tests.Auth;

public sealed class AuthApiTests : IClassFixture<SmartServiceApiFactory>
{
    private readonly SmartServiceApiFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AuthApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("admin@company.com", UserRoleNames.Admin)]
    [InlineData("provider@company.com", UserRoleNames.Provider)]
    [InlineData("customer@company.com", UserRoleNames.Customer)]
    public async Task Login_ReturnsTokenAndRole_ForSeededUsers(string email, string expectedRole)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "P@55word12345"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal(email, payload.Email);
        Assert.Equal(expectedRole, payload.Role);
        Assert.False(string.IsNullOrWhiteSpace(payload.Token));
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenPasswordIsWrong()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("admin@company.com", "WrongPassword1!"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUnauthorized_WhenTokenIsMissing()
    {
        var response = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsProfile_WhenTokenIsValid()
    {
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("admin@company.com", "P@55word12345"));
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(loginPayload);

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginPayload.Token);
        var meResponse = await _client.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var currentUser = await meResponse.Content.ReadFromJsonAsync<CurrentUserResponse>(JsonOptions);
        Assert.NotNull(currentUser);
        Assert.Equal("admin@company.com", currentUser.Email);
        Assert.Equal(UserRoleNames.Admin, currentUser.Role);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenRoleIsAdmin()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Another Admin", "another-admin@company.com", "9876543210", "P@55word12345", UserRoleNames.Admin));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenMobileNumberIsMissing()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Aarav Sharma", "aarav-missing-mobile@example.com", "", "P@55word12345", UserRoleNames.Customer));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WhenFullNameIsTooLong()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(
                new string('a', UserConstraints.FullNameMaxLength + 1),
                "long-name@example.com",
                "9876543210",
                "P@55word12345",
                UserRoleNames.Customer));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_Succeeds_WhenEmailHasSurroundingWhitespace()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Padded Email", "  padded@example.com  ", "9876543210", "P@55word12345", UserRoleNames.Customer));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(payload);
        Assert.Equal("padded@example.com", payload.Email);
    }

    [Fact]
    public async Task Login_LocksAccount_AfterRepeatedFailedAttempts()
    {
        const string email = "lockout@example.com";
        const string password = "P@55word12345";
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Lockout User", email, "9876543210", password, UserRoleNames.Customer));
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failedResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPassword1!"));
            Assert.Equal(HttpStatusCode.Unauthorized, failedResponse.StatusCode);
        }

        var lockedResponse = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, lockedResponse.StatusCode);
        Assert.Contains("locked", await lockedResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateUser_RemovesUser_WhenRoleAssignmentFails()
    {
        using var scope = _factory.Services.CreateScope();
        var accountService = scope.ServiceProvider.GetRequiredService<IIdentityAccountService>();

        var result = await accountService.CreateUserAsync(
            "Orphan User",
            "orphan@example.com",
            "9876543210",
            "P@55word12345",
            "RoleThatDoesNotExist",
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Null(await accountService.FindByEmailAsync("orphan@example.com", CancellationToken.None));
    }

    [Theory]
    [InlineData("")]
    [InlineData("CHANGE_ME_TO_A_LONG_DEVELOPMENT_SIGNING_KEY_32+")]
    [InlineData("too-short")]
    public void Startup_Fails_WhenSigningKeyIsNotConfigured(string signingKey)
    {
        using var misconfiguredFactory = _factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Jwt:SigningKey", signingKey));

        var exception = Assert.Throws<OptionsValidationException>(() => misconfiguredFactory.CreateClient());
        Assert.Contains("Jwt:SigningKey", exception.Message);
    }
}
