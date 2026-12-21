namespace SmartService.Application.ServiceRequests.Dtos;

public sealed record SaveServiceRequestRequest(
    int ServiceId,
    string Description,
    string Address,
    DateOnly PreferredDate,
    TimeOnly PreferredTime,
    decimal? Budget);
