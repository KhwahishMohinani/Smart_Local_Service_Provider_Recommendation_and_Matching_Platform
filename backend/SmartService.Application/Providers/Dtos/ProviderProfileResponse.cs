namespace SmartService.Application.Providers.Dtos;

public sealed record ProviderProfileResponse(
    int Id,
    string UserId,
    string BusinessName,
    string Description,
    string Address,
    decimal Latitude,
    decimal Longitude,
    decimal ServiceRadiusKm,
    string VerificationStatus,
    decimal AverageRating,
    bool IsAvailable,
    bool IsActive,
    DateTime? RateCardAcceptedAtUtc,
    decimal CommissionPercent,
    string? IdentityDocumentType,
    string? IdentityDocumentNumber,
    string? IdentityDocumentFileName,
    IReadOnlyList<ProviderCategoryResponse> Categories,
    IReadOnlyList<ProviderServiceResponse> Services);
