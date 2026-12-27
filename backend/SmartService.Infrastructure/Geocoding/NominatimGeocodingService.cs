using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;

namespace SmartService.Infrastructure.Geocoding;

public sealed class NominatimGeocodingService : IGeocodingService
{
    private readonly HttpClient _httpClient;

    public NominatimGeocodingService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<GeoCoordinate> GeocodeAsync(string address, CancellationToken cancellationToken)
    {
        var requestUri = $"search?q={Uri.EscapeDataString(address)}&format=json&limit=1";

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.GetAsync(requestUri, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new RequestValidationException("Unable to look up that address right now. Please try again.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new RequestValidationException("Unable to look up that address right now. Please try again.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new RequestValidationException("Unable to look up that address right now. Please try again.");
        }

        var results = await response.Content.ReadFromJsonAsync<NominatimPlace[]>(cancellationToken);
        var match = results?.FirstOrDefault();
        if (match is null
            || !decimal.TryParse(match.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
            || !decimal.TryParse(match.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
        {
            throw new RequestValidationException(
                "We could not find that address. Add a locality or city and try again.");
        }

        return new GeoCoordinate(
            decimal.Round(latitude, 6, MidpointRounding.AwayFromZero),
            decimal.Round(longitude, 6, MidpointRounding.AwayFromZero));
    }

    private sealed class NominatimPlace
    {
        [JsonPropertyName("lat")]
        public string Latitude { get; set; } = string.Empty;

        [JsonPropertyName("lon")]
        public string Longitude { get; set; } = string.Empty;
    }
}
