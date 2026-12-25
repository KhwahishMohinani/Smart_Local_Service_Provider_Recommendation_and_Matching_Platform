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
    DateOnly PreferredDate,
    TimeOnly PreferredTime,
    decimal? Budget,
    string Status,
    DateTime CreatedAtUtc,
    MatchedProviderResponse? MatchedProvider);

public sealed record MatchedProviderResponse(
    int BookingId,
    string BusinessName,
    string BookingStatus,
    int MatchScore,
    IReadOnlyList<string> Reasons);
