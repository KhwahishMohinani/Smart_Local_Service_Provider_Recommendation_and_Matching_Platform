namespace SmartService.Application.Auth.Dtos;

public sealed record CurrentUserResponse(
    string UserId,
    string FullName,
    string Email,
    string Role);
