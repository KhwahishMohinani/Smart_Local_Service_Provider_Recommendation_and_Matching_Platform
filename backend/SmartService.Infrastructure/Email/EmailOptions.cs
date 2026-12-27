using SmartService.Application.Notifications;

namespace SmartService.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string AppName { get; set; } = "Smart Local Service";

    public string FrontendUrl { get; set; } = "http://localhost:5173";

    public string[] BlockedDomains { get; set; } = [];

    public string[] AllowedRecipients { get; set; } = [];

    public bool HasUsableFrontendUrl() =>
        Uri.TryCreate(FrontendUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    public EmailSettings ToSettings(bool enabled) =>
        new()
        {
            Enabled = enabled,
            AppName = AppName,
            FrontendUrl = FrontendUrl,
            BlockedDomains = BlockedDomains,
            AllowedRecipients = AllowedRecipients
        };
}
