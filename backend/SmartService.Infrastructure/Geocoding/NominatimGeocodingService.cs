using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using SmartService.Application.Addresses;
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

    public Task<GeocodeMatch?> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var requestUri =
            $"search?q={Uri.EscapeDataString(query)}&format=json&limit=1&countrycodes=in&addressdetails=1";
        return SearchCoreAsync(requestUri, cancellationToken);
    }

    public Task<GeocodeMatch?> SearchStructuredAsync(
        string? street,
        string city,
        string state,
        string pinCode,
        string country,
        CancellationToken cancellationToken)
    {
        var parts = new List<string>
        {
            "format=json",
            "limit=1",
            "countrycodes=in",
            "addressdetails=1",
            $"city={Uri.EscapeDataString(city)}",
            $"state={Uri.EscapeDataString(state)}",
            $"postalcode={Uri.EscapeDataString(pinCode)}",
            $"country={Uri.EscapeDataString(country)}"
        };
        if (!string.IsNullOrWhiteSpace(street))
        {
            parts.Add($"street={Uri.EscapeDataString(street)}");
        }

        return SearchCoreAsync($"search?{string.Join('&', parts)}", cancellationToken);
    }

    private async Task<GeocodeMatch?> SearchCoreAsync(string requestUri, CancellationToken cancellationToken)
    {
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
            return null;
        }

        return new GeocodeMatch(
            decimal.Round(latitude, 6, MidpointRounding.AwayFromZero),
            decimal.Round(longitude, 6, MidpointRounding.AwayFromZero),
            match.PlaceClass ?? string.Empty,
            match.PlaceType ?? string.Empty,
            match.PlaceRank,
            match.Address?.City ?? match.Address?.Town ?? match.Address?.Village,
            match.Address?.State,
            match.Address?.Postcode,
            match.Address?.Suburb ?? match.Address?.Neighbourhood ?? match.Address?.CityDistrict,
            match.DisplayName);
    }

    private sealed class NominatimPlace
    {
        [JsonPropertyName("lat")]
        public string Latitude { get; set; } = string.Empty;

        [JsonPropertyName("lon")]
        public string Longitude { get; set; } = string.Empty;

        [JsonPropertyName("class")]
        public string? PlaceClass { get; set; }

        [JsonPropertyName("type")]
        public string? PlaceType { get; set; }

        [JsonPropertyName("place_rank")]
        public int PlaceRank { get; set; }

        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }

        [JsonPropertyName("address")]
        public NominatimAddress? Address { get; set; }
    }

    private sealed class NominatimAddress
    {
        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("town")]
        public string? Town { get; set; }

        [JsonPropertyName("village")]
        public string? Village { get; set; }

        [JsonPropertyName("state")]
        public string? State { get; set; }

        [JsonPropertyName("postcode")]
        public string? Postcode { get; set; }

        [JsonPropertyName("suburb")]
        public string? Suburb { get; set; }

        [JsonPropertyName("neighbourhood")]
        public string? Neighbourhood { get; set; }

        [JsonPropertyName("city_district")]
        public string? CityDistrict { get; set; }
    }
}
