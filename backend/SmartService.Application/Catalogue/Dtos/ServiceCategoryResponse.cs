namespace SmartService.Application.Catalogue.Dtos;

public sealed record ServiceCategoryResponse(
    int Id,
    string Name,
    string Description,
    bool IsActive);
