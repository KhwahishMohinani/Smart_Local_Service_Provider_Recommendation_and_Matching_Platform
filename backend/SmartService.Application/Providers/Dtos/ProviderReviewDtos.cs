using SmartService.Application.Addresses.Dtos;

namespace SmartService.Application.Providers.Dtos;

public sealed record ProviderRevisionResponse(
    string Status,
    bool RequiresReview,
    string? FullName,
    string BusinessName,
    string Address,
    PostalAddressResponse PostalAddress,
    decimal Latitude,
    decimal Longitude,
    DateTime? RateCardAcceptedAtUtc,
    string? IdentityDocumentType,
    string? IdentityDocumentNumber,
    string? IdentityDocumentFileName,
    bool HasNewIdentityDocument,
    IReadOnlyList<ProviderCategoryResponse> Categories,
    IReadOnlyList<ProviderServiceResponse> Services);

public sealed record ProviderVerificationEventResponse(
    int Id,
    string Action,
    bool IsRevision,
    string? Reason,
    string ActorName,
    DateTime OccurredAtUtc);

public sealed record UpdateProviderExperienceRequest(int ExperienceYears);
