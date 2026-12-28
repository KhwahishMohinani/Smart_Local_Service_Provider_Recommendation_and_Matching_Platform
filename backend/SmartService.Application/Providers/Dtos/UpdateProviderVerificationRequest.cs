namespace SmartService.Application.Providers.Dtos;

public sealed record UpdateProviderVerificationRequest(
    string Status,
    int? ProfileVersion = null,
    string? Reason = null);
