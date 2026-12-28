namespace SmartService.Application.Account.Dtos;

public sealed record AccountProfileResponse(
    string FullName,
    string Email,
    string? MobileNumber,
    bool PendingNameReview = false);

public sealed record UpdateAccountProfileRequest(string? FullName);
