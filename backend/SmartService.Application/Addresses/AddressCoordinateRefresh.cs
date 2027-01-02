using Microsoft.Extensions.Logging;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Matching;
using SmartService.Application.Providers;
using SmartService.Domain.Addresses;
using SmartService.Domain.Entities;

namespace SmartService.Application.Addresses;

public sealed class AddressCoordinateRefresh
{
    private readonly IMatchingStore _matchingStore;
    private readonly IGeocodingService _geocodingService;
    private readonly ILogger<AddressCoordinateRefresh> _logger;

    public AddressCoordinateRefresh(
        IMatchingStore matchingStore,
        IGeocodingService geocodingService,
        ILogger<AddressCoordinateRefresh> logger)
    {
        _matchingStore = matchingStore;
        _geocodingService = geocodingService;
        _logger = logger;
    }

    public async Task RefreshForMatchingAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        if (!GeocodeMatchRules.IsPreciseEnough(serviceRequest.GeocodePrecision))
        {
            var match = await GeocodeSavedAddressAsync(serviceRequest, cancellationToken);
            Apply(serviceRequest, match);
        }

        var providers = await _matchingStore.ListTrackedCandidatesAsync(serviceRequest.ServiceId, cancellationToken);
        foreach (var provider in providers)
        {
            if (GeocodeMatchRules.IsPreciseEnough(provider.GeocodePrecision))
            {
                continue;
            }

            try
            {
                var match = await GeocodeSavedAddressAsync(provider, cancellationToken);
                Apply(provider, match);
            }
            catch (RequestValidationException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Could not refresh map coordinates for provider {ProviderId} before matching.",
                    provider.Id);
            }
        }

        await _matchingStore.SaveChangesAsync(cancellationToken);
    }

    private async Task<GeocodeMatch> GeocodeSavedAddressAsync(
        IPostalAddress address,
        CancellationToken cancellationToken)
    {
        if (PostalAddress.HasStructuredFields(address))
        {
            return await PostalAddressGeocoder.GeocodeAsync(
                _geocodingService,
                ToValues(address),
                cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(address.Address))
        {
            throw new RequestValidationException(PostalAddressGeocoder.NotFoundMessage);
        }

        return await PostalAddressGeocoder.GeocodeDisplayAddressAsync(
            _geocodingService,
            address.Address,
            cancellationToken);
    }

    private static PostalAddressValues ToValues(IPostalAddress address)
    {
        return new PostalAddressValues(
            address.Country,
            address.State,
            address.City,
            address.PinCode,
            address.Area,
            address.Road,
            address.Building,
            address.Landmark,
            address.Address);
    }

    private static void Apply(ServiceRequest serviceRequest, GeocodeMatch match)
    {
        serviceRequest.Latitude = match.Latitude;
        serviceRequest.Longitude = match.Longitude;
        serviceRequest.GeocodePrecision = GeocodeMatchRules.NormalizePrecision(match.Precision);
    }

    private static void Apply(ProviderProfile profile, GeocodeMatch match)
    {
        profile.Latitude = match.Latitude;
        profile.Longitude = match.Longitude;
        profile.GeocodePrecision = GeocodeMatchRules.NormalizePrecision(match.Precision);
    }
}
