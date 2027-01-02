using SmartService.Application.Addresses.Dtos;

namespace SmartService.Application.ServiceRequests.Dtos;

public sealed record SaveServiceRequestRequest(
    int ServiceId,
    string Description,
    PostalAddressRequest Address,
    DateOnly PreferredDate,
    TimeOnly PreferredTime);
