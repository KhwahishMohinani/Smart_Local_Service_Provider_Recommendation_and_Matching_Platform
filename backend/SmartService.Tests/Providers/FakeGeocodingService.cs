using SmartService.Application.Addresses;
using SmartService.Application.Providers;

namespace SmartService.Tests.Providers;

public sealed class FakeGeocodingService : IGeocodingService
{
    public Task<GeocodeMatch?> SearchAsync(string query, CancellationToken cancellationToken)
    {
        return Task.FromResult<GeocodeMatch?>(CreateMatch());
    }

    public Task<GeocodeMatch?> SearchStructuredAsync(
        string? street,
        string city,
        string state,
        string pinCode,
        string country,
        CancellationToken cancellationToken)
    {
        return Task.FromResult<GeocodeMatch?>(CreateMatch());
    }

    internal static GeocodeMatch CreateMatch()
    {
        return new GeocodeMatch(
            26.2389m,
            73.0243m,
            "place",
            "suburb",
            19,
            "Jodhpur",
            "Rajasthan",
            "342001",
            "Ratanada",
            "Ratanada, Jodhpur, Rajasthan, India");
    }
}
