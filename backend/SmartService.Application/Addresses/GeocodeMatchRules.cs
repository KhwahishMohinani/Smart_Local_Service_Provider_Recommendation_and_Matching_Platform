namespace SmartService.Application.Addresses;

internal static class GeocodeMatchRules
{
    public const int PrecisionMaxLength = 32;

    // Nominatim place_rank 16 is city-level; anything coarser is too vague for nearby matching.
    private const int CoarsestAcceptedPlaceRank = 16;

    private static readonly HashSet<string> CoarsePlaceTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "city",
        "town",
        "municipality",
        "state",
        "country",
        "county",
        "state_district",
        "district",
        "region",
        "administrative"
    };

    public static bool IsPreciseEnough(string? precision)
    {
        return !string.IsNullOrWhiteSpace(precision)
            && !CoarsePlaceTypes.Contains(precision.Trim());
    }

    public static bool CanReuseCoordinates(string savedAddress, string nextAddress, string? precision)
    {
        return string.Equals(savedAddress.Trim(), nextAddress.Trim(), StringComparison.OrdinalIgnoreCase)
            && IsPreciseEnough(precision);
    }

    public static bool IsLocalEnough(GeocodeMatch match)
    {
        if (match.PlaceRank > 0 && match.PlaceRank <= CoarsestAcceptedPlaceRank)
        {
            return false;
        }

        return !CoarsePlaceTypes.Contains(match.PlaceType) && !CoarsePlaceTypes.Contains(match.PlaceClass);
    }

    public static bool IsAcceptable(GeocodeMatch match, PostalAddressValues address)
    {
        if (!IsLocalEnough(match))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(match.State) && !PlaceEquals(match.State, address.State))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(match.City)
            && !PlaceEquals(match.City, address.City)
            && !PlaceEquals(match.Suburb, address.City))
        {
            return false;
        }

        return true;
    }

    public static string NormalizePrecision(string? precision)
    {
        var value = string.IsNullOrWhiteSpace(precision) ? "place" : precision.Trim().ToLowerInvariant();
        return value.Length <= PrecisionMaxLength ? value : value[..PrecisionMaxLength];
    }

    private static bool PlaceEquals(string? left, string? right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
        {
            return false;
        }

        var normalizedLeft = NormalizePlace(left);
        var normalizedRight = NormalizePlace(right);
        return normalizedLeft == normalizedRight
            || normalizedLeft.Contains(normalizedRight, StringComparison.Ordinal)
            || normalizedRight.Contains(normalizedLeft, StringComparison.Ordinal);
    }

    private static string NormalizePlace(string value)
    {
        return string.Join(
            ' ',
            value.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
