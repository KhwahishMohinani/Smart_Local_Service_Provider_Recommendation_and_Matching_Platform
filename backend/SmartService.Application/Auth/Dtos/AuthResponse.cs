namespace SmartService.Application.Auth.Dtos;

public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    string UserId,
    string FullName,
    string Email,
    string Role);
