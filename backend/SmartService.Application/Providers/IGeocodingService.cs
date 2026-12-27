namespace SmartService.Application.Providers;

public interface IGeocodingService
{
    Task<GeoCoordinate> GeocodeAsync(string address, CancellationToken cancellationToken);
}
