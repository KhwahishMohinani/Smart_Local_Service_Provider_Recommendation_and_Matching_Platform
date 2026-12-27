namespace SmartService.Infrastructure.Email;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public bool Enabled { get; set; }

    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Defaults to <see cref="Username"/> when left empty.
    /// </summary>
    public string? FromAddress { get; set; }

    public string SenderAddress => string.IsNullOrWhiteSpace(FromAddress) ? Username : FromAddress;

    public bool IsUsable() =>
        !Enabled
        || (!string.IsNullOrWhiteSpace(Host)
            && Port is > 0 and <= 65535
            && !string.IsNullOrWhiteSpace(Username)
            && !string.IsNullOrWhiteSpace(Password));
}
