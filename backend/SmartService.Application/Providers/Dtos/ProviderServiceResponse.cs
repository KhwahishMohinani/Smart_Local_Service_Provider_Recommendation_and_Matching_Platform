namespace SmartService.Application.Providers.Dtos;

public sealed record ProviderServiceResponse(
    int Id,
    int ServiceId,
    int CategoryId,
    string ServiceName,
    string CategoryName,
    decimal CustomerPrice,
    decimal CommissionPercent,
    decimal CommissionAmount,
    decimal KitDeduction,
    decimal PartnerTakeHome);
