using SmartService.Application.Providers;

namespace SmartService.Tests.Providers;

public sealed class FakeGeocodingService : IGeocodingService
{
    public Task<GeoCoordinate> GeocodeAsync(string address, CancellationToken cancellationToken)
    {
        return Task.FromResult(new GeoCoordinate(26.2389m, 73.0243m));
    }
}
