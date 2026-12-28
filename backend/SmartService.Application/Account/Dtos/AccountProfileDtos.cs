namespace SmartService.Application.Account.Dtos;

public sealed record AccountProfileResponse(
    string FullName,
    string Email,
    string? MobileNumber);

public sealed record UpdateAccountProfileRequest(string? FullName);
