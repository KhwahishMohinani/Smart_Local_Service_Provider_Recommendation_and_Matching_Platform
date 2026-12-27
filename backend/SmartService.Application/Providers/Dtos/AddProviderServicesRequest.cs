namespace SmartService.Application.Providers.Dtos;

public sealed record AddProviderServicesRequest(
    IReadOnlyList<int> ServiceIds,
    int ExperienceYears);
