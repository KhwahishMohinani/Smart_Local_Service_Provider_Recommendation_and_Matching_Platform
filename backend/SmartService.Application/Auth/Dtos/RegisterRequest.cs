namespace SmartService.Application.Auth.Dtos;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string MobileNumber,
    string Password,
    string Role);
