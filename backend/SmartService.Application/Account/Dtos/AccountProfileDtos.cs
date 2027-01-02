using SmartService.Application.Addresses.Dtos;

namespace SmartService.Application.Account.Dtos;

public sealed record AccountProfileResponse(
    string FullName,
    string Email,
    string? MobileNumber,
    bool PendingNameReview = false,
    PostalAddressResponse? PostalAddress = null,
    string? Address = null);

public sealed record UpdateAccountProfileRequest(
    string? FullName,
    PostalAddressRequest? Address = null);
