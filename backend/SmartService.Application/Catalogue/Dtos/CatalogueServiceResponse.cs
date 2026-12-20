namespace SmartService.Application.Catalogue.Dtos;

public sealed record CatalogueServiceResponse(
    int Id,
    string Name,
    string Description,
    int CategoryId,
    string CategoryName,
    bool IsActive,
    decimal CustomerPrice,
    decimal KitDeduction,
    decimal CommissionPercent,
    decimal CommissionAmount,
    decimal PartnerTakeHome);
