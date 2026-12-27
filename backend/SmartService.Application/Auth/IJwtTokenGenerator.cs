namespace SmartService.Application.Auth;

public interface IJwtTokenGenerator
{
    AccessToken Generate(AuthenticatedUser user);
}

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);
