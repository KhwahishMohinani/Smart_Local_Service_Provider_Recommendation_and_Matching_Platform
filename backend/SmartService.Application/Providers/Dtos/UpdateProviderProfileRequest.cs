using SmartService.Application.Addresses.Dtos;

namespace SmartService.Application.Providers.Dtos;

public sealed record UpdateProviderProfileRequest(
    string BusinessName,
    string Description,
    PostalAddressRequest Address,
    decimal ServiceRadiusKm,
    bool IsAvailable);
