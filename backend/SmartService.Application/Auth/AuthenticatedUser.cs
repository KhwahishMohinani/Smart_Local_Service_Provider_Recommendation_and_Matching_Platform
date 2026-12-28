namespace SmartService.Application.Auth;

public sealed record AuthenticatedUser(
    string Id,
    string FullName,
    string Email,
    string Role,
    bool IsActive,
    string SecurityStamp);
