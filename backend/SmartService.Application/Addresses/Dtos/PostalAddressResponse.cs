namespace SmartService.Application.Addresses.Dtos;

public sealed record PostalAddressResponse(
    string Country,
    string State,
    string City,
    string PinCode,
    string Area,
    string Road,
    string Building,
    string Landmark);
