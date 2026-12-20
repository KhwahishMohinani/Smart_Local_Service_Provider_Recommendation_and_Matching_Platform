namespace SmartService.Application.Auth.Dtos;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string Role);
