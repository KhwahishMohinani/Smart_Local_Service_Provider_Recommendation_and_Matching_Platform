namespace SmartService.Application.Auth;

public static class PasswordResetRules
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(30);

    public const string InvalidLinkMessage = "This reset link is invalid or has expired. Request a new one.";
}
