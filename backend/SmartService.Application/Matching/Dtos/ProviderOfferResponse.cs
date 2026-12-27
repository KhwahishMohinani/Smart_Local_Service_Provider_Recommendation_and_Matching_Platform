namespace SmartService.Application.Matching.Dtos;

public sealed record ProviderOfferResponse(
    int OfferId,
    int ServiceRequestId,
    string ServiceName,
    string CategoryName,
    string Description,
    string Address,
    decimal DistanceKm,
    DateOnly PreferredDate,
    TimeOnly PreferredTime,
    decimal Price,
    DateTime OfferedAtUtc,
    DateTime ExpiresAtUtc,
    int RemainingSeconds);
