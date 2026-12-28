using SmartService.Application.Notifications;
using SmartService.Infrastructure.Email;

namespace SmartService.Tests.Notifications;

public sealed class EmailSettingsTests
{
    [Fact]
    public void CanSendTo_SkipsBlockedDomainsAndInvalidAddresses()
    {
        var settings = new EmailSettings
        {
            AppName = "Test",
            FrontendUrl = "http://localhost:5173",
            BlockedDomains = ["company.com"]
        };

        Assert.False(settings.CanSendTo("admin@Company.com"));
        Assert.False(settings.CanSendTo("not-an-address"));
        Assert.True(settings.CanSendTo("someone@gmail.com"));
    }

    [Fact]
    public void CanSendTo_HonoursTheAllowlist()
    {
        var settings = new EmailSettings
        {
            AppName = "Test",
            FrontendUrl = "http://localhost:5173",
            AllowedRecipients = ["me@gmail.com"]
        };

        Assert.True(settings.CanSendTo("ME@gmail.com"));
        Assert.False(settings.CanSendTo("other@gmail.com"));
    }

    [Fact]
    public void SmtpOptions_RequireCredentialsOnlyWhenEnabled()
    {
        Assert.True(new SmtpOptions().IsUsable());
        Assert.False(new SmtpOptions { Enabled = true }.IsUsable());
        Assert.True(new SmtpOptions { Enabled = true, Username = "a@gmail.com", Password = "secret" }.IsUsable());
    }
}
