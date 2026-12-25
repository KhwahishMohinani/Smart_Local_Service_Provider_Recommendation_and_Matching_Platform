namespace SmartService.Application.Catalogue.Dtos;

public sealed record CreateServiceCategoryRequest(
    string Name,
    string Description);
