using SmartService.Application.Addresses;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;

namespace SmartService.Tests.Addresses;

public sealed class PostalAddressGeocoderTests
{
    [Fact]
    public async Task GeocodeAsync_SkipsCityCentreResultsAndKeepsThePinMatch()
    {
        var geocoding = new ScriptedGeocodingService(
            structured: [CityMatch(), CityMatch()],
            freeText:
            [
                null,
                null,
                null,
                PinMatch()
            ]);

        var match = await PostalAddressGeocoder.GeocodeAsync(
            geocoding,
            JaipurAddress(),
            CancellationToken.None);

        Assert.Equal(26.912202m, match.Latitude);
        Assert.Equal(75.720697m, match.Longitude);
        Assert.Equal("postcode", match.PlaceType);
    }

    [Fact]
    public async Task GeocodeAsync_UsesRoadAndPin_WhenTheBuildingCannotBeFound()
    {
        var geocoding = new ScriptedGeocodingService(
            structured: [null, RoadMatch()],
            freeText: []);

        var match = await PostalAddressGeocoder.GeocodeAsync(
            geocoding,
            JaipurAddress(),
            CancellationToken.None);

        Assert.Equal(26.921787m, match.Latitude);
        Assert.Equal(75.723899m, match.Longitude);
        Assert.Equal("secondary", match.PlaceType);
        Assert.Equal(2, geocoding.StructuredCallCount);
    }

    [Fact]
    public async Task GeocodeAsync_Throws_WhenOnlyCityCentreMatchesExist()
    {
        var geocoding = new ScriptedGeocodingService(
            structured: [CityMatch(), CityMatch()],
            freeText: [CityMatch(), CityMatch(), CityMatch(), CityMatch(), CityMatch(), CityMatch()]);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            PostalAddressGeocoder.GeocodeAsync(geocoding, JaipurAddress(), CancellationToken.None));

        Assert.Equal(PostalAddressGeocoder.NotFoundMessage, exception.Message);
    }

    private static PostalAddressValues JaipurAddress()
    {
        return new PostalAddressValues(
            "India",
            "Rajasthan",
            "Jaipur",
            "302034",
            "Kanakpura",
            "Sirsi Road",
            "Unnati Nilay",
            string.Empty,
            "Unnati Nilay, Sirsi Road, Kanakpura, Jaipur, Rajasthan 302034, India");
    }

    private static GeocodeMatch CityMatch()
    {
        return new GeocodeMatch(
            26.915458m,
            75.818982m,
            "place",
            "city",
            16,
            "Jaipur",
            "Rajasthan",
            "302001",
            null,
            "Jaipur, Rajasthan, India");
    }

    private static GeocodeMatch PinMatch()
    {
        return new GeocodeMatch(
            26.912202m,
            75.720697m,
            "place",
            "postcode",
            21,
            "Jaipur Municipal Corporation",
            "Rajasthan",
            "302034",
            null,
            "302034, Jaipur, Rajasthan, India");
    }

    private static GeocodeMatch RoadMatch()
    {
        return new GeocodeMatch(
            26.921787m,
            75.723899m,
            "highway",
            "secondary",
            26,
            "Jaipur",
            "Rajasthan",
            "302001",
            "Panchyawala",
            "Sirsi Road, Jaipur, Rajasthan, India");
    }

    private sealed class ScriptedGeocodingService : IGeocodingService
    {
        private readonly Queue<GeocodeMatch?> _structured;
        private readonly Queue<GeocodeMatch?> _freeText;

        public ScriptedGeocodingService(IEnumerable<GeocodeMatch?> structured, IEnumerable<GeocodeMatch?> freeText)
        {
            _structured = new Queue<GeocodeMatch?>(structured);
            _freeText = new Queue<GeocodeMatch?>(freeText);
        }

        public int StructuredCallCount { get; private set; }

        public Task<GeocodeMatch?> SearchAsync(string query, CancellationToken cancellationToken)
        {
            return Task.FromResult(_freeText.Count > 0 ? _freeText.Dequeue() : null);
        }

        public Task<GeocodeMatch?> SearchStructuredAsync(
            string? street,
            string city,
            string state,
            string pinCode,
            string country,
            CancellationToken cancellationToken)
        {
            StructuredCallCount++;
            return Task.FromResult(_structured.Count > 0 ? _structured.Dequeue() : null);
        }
    }
}
