using SmartService.Application.Addresses;

namespace SmartService.Application.Providers;

public interface IGeocodingService
{
    Task<GeocodeMatch?> SearchAsync(string query, CancellationToken cancellationToken);

    Task<GeocodeMatch?> SearchStructuredAsync(
        string? street,
        string city,
        string state,
        string pinCode,
        string country,
        CancellationToken cancellationToken);
}
