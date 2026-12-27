namespace SmartService.Application.Providers.Dtos;

public sealed record UpdateProviderProfileRequest(
    string BusinessName,
    string Description,
    string Address,
    decimal ServiceRadiusKm,
    bool IsAvailable);
