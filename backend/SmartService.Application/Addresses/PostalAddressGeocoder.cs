using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;
using SmartService.Domain.Addresses;

namespace SmartService.Application.Addresses;

internal static class PostalAddressGeocoder
{
    public const string NotFoundMessage =
        "We could not find that address. Check the area, city, and PIN code, then try again.";

    public static async Task<GeocodeMatch> GeocodeAsync(
        IGeocodingService geocodingService,
        PostalAddressValues address,
        CancellationToken cancellationToken)
    {
        var street = string.Join(
            ' ',
            new[] { address.Building, address.Road }.Where(part => !string.IsNullOrWhiteSpace(part)));
        var structured = await SearchStructuredIfAcceptableAsync(
            geocodingService,
            street,
            address,
            cancellationToken);
        if (structured is not null)
        {
            return structured;
        }

        // Building names are often missing from the map, but the road plus PIN can still
        // place two nearby addresses on the same stretch of street.
        if (!string.IsNullOrWhiteSpace(address.Road)
            && !string.Equals(street, address.Road.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var roadMatch = await SearchStructuredIfAcceptableAsync(
                geocodingService,
                address.Road,
                address,
                cancellationToken);
            if (roadMatch is not null)
            {
                return roadMatch;
            }
        }

        foreach (var query in PostalAddress.GeocodeQueries(
                     address.Building,
                     address.Road,
                     address.Area,
                     address.Landmark,
                     address.City,
                     address.State,
                     address.PinCode,
                     address.Country))
        {
            var match = await geocodingService.SearchAsync(query, cancellationToken);
            if (match is not null && GeocodeMatchRules.IsAcceptable(match, address))
            {
                return match;
            }
        }

        throw new RequestValidationException(NotFoundMessage);
    }

    public static async Task<GeocodeMatch> GeocodeDisplayAddressAsync(
        IGeocodingService geocodingService,
        string displayAddress,
        CancellationToken cancellationToken)
    {
        var match = await geocodingService.SearchAsync(displayAddress, cancellationToken);
        if (match is not null && GeocodeMatchRules.IsLocalEnough(match))
        {
            return match;
        }

        throw new RequestValidationException(NotFoundMessage);
    }

    private static async Task<GeocodeMatch?> SearchStructuredIfAcceptableAsync(
        IGeocodingService geocodingService,
        string? street,
        PostalAddressValues address,
        CancellationToken cancellationToken)
    {
        var match = await geocodingService.SearchStructuredAsync(
            street,
            address.City,
            address.State,
            address.PinCode,
            address.Country,
            cancellationToken);
        return match is not null && GeocodeMatchRules.IsAcceptable(match, address) ? match : null;
    }
}
