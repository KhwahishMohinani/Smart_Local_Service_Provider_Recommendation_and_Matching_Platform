using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using SmartService.Application.Auth;
using SmartService.Application.Auth.Dtos;
using SmartService.Application.Notifications;
using SmartService.Tests.Auth;
using SmartService.Tests.Bookings;
using static SmartService.Tests.Bookings.BookingApiClient;

namespace SmartService.Tests.Notifications;

public sealed class PasswordResetApiTests : IClassFixture<SmartServiceApiFactory>
{
    private const string NewPassword = "N3w-Password!";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SmartServiceApiFactory _factory;
    private readonly BookingApiClient _api;

    public PasswordResetApiTests(SmartServiceApiFactory factory)
    {
        _factory = factory;
        _api = new BookingApiClient(factory);
        _factory.Emails.Clear();
    }

    [Fact]
    public async Task ForgotPassword_EmailsALink_ThatResetsThePasswordOnce()
    {
        var email = await _api.RegisterCustomerAsync();

        var (userId, token) = await RequestResetLinkAsync(email);
        var reset = await ResetAsync(userId, token, NewPassword);
        var reused = await ResetAsync(userId, token, "An0ther-Password!");

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
        Assert.Equal(PasswordResetRules.InvalidLinkMessage, await ReadMessageAsync(reused));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, NewPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Password)).StatusCode);

        await _factory.DispatchEmailsAsync();
        Assert.Contains(_factory.Emails.SentTo(email), message => message.Subject == "Your password was changed");
    }

    [Fact]
    public async Task Emails_EncodeTheRecipientsNameInHtml()
    {
        const string email = "markup@example.com";
        await _api.Http.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("<b>Asha</b>", email, "9876543210", Password, "Customer"));

        await ForgotAsync(email);
        await _factory.DispatchEmailsAsync();

        var message = Assert.Single(_factory.Emails.SentTo(email));
        Assert.Contains("&lt;b&gt;Asha&lt;/b&gt;", message.HtmlBody);
        Assert.DoesNotContain("<b>Asha</b>", message.HtmlBody);
    }

    [Fact]
    public async Task ForgotPassword_GivesTheSameResponse_ForAnUnknownEmail()
    {
        var response = await ForgotAsync("nobody@example.com");
        await _factory.DispatchEmailsAsync();

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(_factory.Emails.SentTo("nobody@example.com"));
    }

    [Fact]
    public async Task ForgotPassword_SendsOnlyOneEmail_DuringTheCooldown()
    {
        var email = await _api.RegisterCustomerAsync();
        _api.PinClock(dayOffset: 1, hour: 9, minute: 0);

        await ForgotAsync(email);
        await ForgotAsync(email);
        await _factory.DispatchEmailsAsync();
        Assert.Single(_factory.Emails.SentTo(email));

        _api.AdvanceClock(EmailNotificationService.RepeatCooldown);
        await ForgotAsync(email);
        await _factory.DispatchEmailsAsync();
        Assert.Equal(2, _factory.Emails.SentTo(email).Count);
    }

    [Fact]
    public async Task ResetPassword_RejectsAWeakPassword_AndKeepsTheLinkUsable()
    {
        var email = await _api.RegisterCustomerAsync();
        var (userId, token) = await RequestResetLinkAsync(email);

        var weak = await ResetAsync(userId, token, "weak");
        var strong = await ResetAsync(userId, token, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.NotEqual(PasswordResetRules.InvalidLinkMessage, await ReadMessageAsync(weak));
        Assert.Equal(HttpStatusCode.NoContent, strong.StatusCode);
    }

    [Theory]
    [InlineData("%%%")]
    [InlineData("bm90LWEtdG9rZW4")]
    public async Task ResetPassword_RejectsATamperedToken(string token)
    {
        var userId = await _api.GetUserIdAsync(Customer);

        var response = await ResetAsync(userId, token, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(PasswordResetRules.InvalidLinkMessage, await ReadMessageAsync(response));
    }

    [Fact]
    public async Task ResetPassword_UnlocksALockedAccount()
    {
        var email = await _api.RegisterCustomerAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LoginAsync(email, "WrongPassword1!");
        }

        var (userId, token) = await RequestResetLinkAsync(email);
        await ResetAsync(userId, token, NewPassword);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task ResetPassword_RevokesExistingJwt()
    {
        var email = await _api.RegisterCustomerAsync();
        var loginResponse = await LoginAsync(email, Password);
        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(loginPayload);

        var (userId, token) = await RequestResetLinkAsync(email);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(userId, token, NewPassword)).StatusCode);

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginPayload.Token);
        var meResponse = await _api.Http.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_QueuesOnlyOneEmail_WhenRequestedInParallel()
    {
        var email = await _api.RegisterCustomerAsync();
        _api.PinClock(dayOffset: 2, hour: 9, minute: 0);

        var tasks = Enumerable.Range(0, 10)
            .Select(_ => ForgotAsync(email))
            .ToArray();
        await Task.WhenAll(tasks);
        await _factory.DispatchEmailsAsync();

        Assert.Single(_factory.Emails.SentTo(email));
    }

    [Fact]
    public async Task ForgotPassword_IsRateLimited()
    {
        using var limitedFactory = _factory.WithWebHostBuilder(builder =>
            builder.UseSetting("RateLimiting:PasswordResetPerMinute", "2"));
        using var client = limitedFactory.CreateClient();
        var request = new ForgotPasswordRequest("nobody@example.com");

        await client.PostAsJsonAsync("/api/auth/forgot-password", request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", request);
        var limited = await client.PostAsJsonAsync("/api/auth/forgot-password", request);

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("Too many attempts", await ReadMessageAsync(limited));
    }

    private async Task<(string UserId, string Token)> RequestResetLinkAsync(string email)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await ForgotAsync(email)).StatusCode);
        await _factory.DispatchEmailsAsync();

        var message = Assert.Single(_factory.Emails.SentTo(email));
        var link = message.TextBody
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Single(part => part.Contains("/reset-password?", StringComparison.Ordinal));
        var query = QueryHelpers.ParseQuery(new Uri(link).Query);
        return (query["userId"].ToString(), query["token"].ToString());
    }

    private Task<HttpResponseMessage> ForgotAsync(string email) =>
        _api.Http.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest(email));

    private Task<HttpResponseMessage> ResetAsync(string userId, string token, string newPassword) =>
        _api.Http.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequest(userId, token, newPassword));

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _api.Http.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
}
