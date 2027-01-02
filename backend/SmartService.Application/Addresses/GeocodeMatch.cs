namespace SmartService.Application.Addresses;

public sealed record GeocodeMatch(
    decimal Latitude,
    decimal Longitude,
    string PlaceClass,
    string PlaceType,
    int PlaceRank,
    string? City,
    string? State,
    string? PinCode,
    string? Suburb,
    string? DisplayName)
{
    public string Precision =>
        string.IsNullOrWhiteSpace(PlaceType) ? "place" : PlaceType.Trim().ToLowerInvariant();
}
