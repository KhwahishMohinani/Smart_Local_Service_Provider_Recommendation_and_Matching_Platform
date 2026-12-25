using System.Text;

namespace SmartService.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public const int MinimumSigningKeyBytes = 32;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 120;

    public bool HasUsableSigningKey()
    {
        return !string.IsNullOrWhiteSpace(SigningKey)
            && !SigningKey.StartsWith("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
            && Encoding.UTF8.GetByteCount(SigningKey) >= MinimumSigningKeyBytes;
    }
}
