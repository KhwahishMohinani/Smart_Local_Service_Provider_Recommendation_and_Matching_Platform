namespace SmartService.Application.Catalogue.Dtos;

public sealed record UpdateCatalogueServiceRequest(
    int CategoryId,
    string Name,
    string Description,
    decimal CustomerPrice,
    decimal KitDeduction);
