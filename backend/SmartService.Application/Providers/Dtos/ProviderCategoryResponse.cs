namespace SmartService.Application.Providers.Dtos;

public sealed record ProviderCategoryResponse(
    int CategoryId,
    string CategoryName,
    int ExperienceYears);
