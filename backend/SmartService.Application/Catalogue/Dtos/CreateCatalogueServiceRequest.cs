namespace SmartService.Application.Catalogue.Dtos;

public sealed record CreateCatalogueServiceRequest(
    int CategoryId,
    string Name,
    string Description,
    decimal CustomerPrice,
    decimal KitDeduction);
