namespace SmartService.Application.Notifications;

public sealed class EmailSettings
{
    public bool Enabled { get; init; }

    public string AppName { get; init; } = "Smart Local Service";

    public string FrontendUrl { get; init; } = "http://localhost:5173";

    /// <summary>
    /// Domains that never receive email, such as the demo accounts' domain.
    /// </summary>
    public IReadOnlyList<string> BlockedDomains { get; init; } = [];

    /// <summary>
    /// When set, only these addresses receive email.
    /// </summary>
    public IReadOnlyList<string> AllowedRecipients { get; init; } = [];

    public bool CanSendTo(string address)
    {
        var separator = address.LastIndexOf('@');
        if (separator <= 0 || separator == address.Length - 1)
        {
            return false;
        }

        var domain = address[(separator + 1)..];
        if (BlockedDomains.Contains(domain, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        return AllowedRecipients.Count == 0
            || AllowedRecipients.Contains(address, StringComparer.OrdinalIgnoreCase);
    }

    public string LinkTo(string path) => $"{FrontendUrl.TrimEnd('/')}/{path.TrimStart('/')}";
}
