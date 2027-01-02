using SmartService.Application.Addresses.Dtos;

namespace SmartService.Application.ServiceRequests.Dtos;

public sealed record ServiceRequestResponse(
    int Id,
    int ServiceId,
    string ServiceName,
    int CategoryId,
    string CategoryName,
    decimal CustomerPrice,
    string Description,
    string Address,
    PostalAddressResponse PostalAddress,
    DateOnly PreferredDate,
    TimeOnly PreferredTime,
    string Status,
    DateTime CreatedAtUtc,
    MatchedProviderResponse? MatchedProvider);

public sealed record MatchedProviderResponse(
    int BookingId,
    string BusinessName,
    string BookingStatus,
    string? PaymentStatus,
    int? CustomerRatingStars,
    string? CustomerRatingComment,
    bool CanRate,
    int MatchScore,
    IReadOnlyList<string> Reasons);
