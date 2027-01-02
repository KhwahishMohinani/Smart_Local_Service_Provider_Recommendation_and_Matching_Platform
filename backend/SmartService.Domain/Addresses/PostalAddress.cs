using System.Text.RegularExpressions;

namespace SmartService.Domain.Addresses;

public static partial class PostalAddress
{
    public const string DefaultCountry = "India";
    public const int CountryMaxLength = 60;
    public const int StateMaxLength = 60;
    public const int CityMaxLength = 80;
    public const int PinCodeLength = 6;
    public const int AreaMaxLength = 80;
    public const int RoadMaxLength = 80;
    public const int BuildingMaxLength = 80;
    public const int LandmarkMaxLength = 80;
    public const int AddressMaxLength = 500;

    public static readonly IReadOnlyList<string> IndianStatesAndUnionTerritories =
    [
        "Andaman and Nicobar Islands",
        "Andhra Pradesh",
        "Arunachal Pradesh",
        "Assam",
        "Bihar",
        "Chandigarh",
        "Chhattisgarh",
        "Dadra and Nagar Haveli and Daman and Diu",
        "Delhi",
        "Goa",
        "Gujarat",
        "Haryana",
        "Himachal Pradesh",
        "Jammu and Kashmir",
        "Jharkhand",
        "Karnataka",
        "Kerala",
        "Ladakh",
        "Lakshadweep",
        "Madhya Pradesh",
        "Maharashtra",
        "Manipur",
        "Meghalaya",
        "Mizoram",
        "Nagaland",
        "Odisha",
        "Puducherry",
        "Punjab",
        "Rajasthan",
        "Sikkim",
        "Tamil Nadu",
        "Telangana",
        "Tripura",
        "Uttar Pradesh",
        "Uttarakhand",
        "West Bengal"
    ];

    public static bool HasStructuredFields(IPostalAddress address)
    {
        return !string.IsNullOrWhiteSpace(address.State)
            && !string.IsNullOrWhiteSpace(address.City)
            && !string.IsNullOrWhiteSpace(address.PinCode)
            && !string.IsNullOrWhiteSpace(address.Area)
            && !string.IsNullOrWhiteSpace(address.Building);
    }

    public static bool IsIndianState(string? state)
    {
        return TryCanonicalState(state, out _);
    }

    public static bool TryCanonicalState(string? state, out string canonicalState)
    {
        canonicalState = string.Empty;
        if (string.IsNullOrWhiteSpace(state))
        {
            return false;
        }

        var match = IndianStatesAndUnionTerritories.FirstOrDefault(candidate =>
            string.Equals(candidate, state.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            return false;
        }

        canonicalState = match;
        return true;
    }

    public static bool IsValidPinCode(string? pinCode)
    {
        return !string.IsNullOrWhiteSpace(pinCode) && PinCodePattern().IsMatch(pinCode.Trim());
    }

    public static string Format(IPostalAddress address)
    {
        return Format(
            address.Building,
            address.Road,
            address.Area,
            address.Landmark,
            address.City,
            address.State,
            address.PinCode,
            address.Country);
    }

    public static string Format(
        string building,
        string? road,
        string area,
        string? landmark,
        string city,
        string state,
        string pinCode,
        string country)
    {
        var parts = new List<string>();
        AddPart(parts, building);
        AddPart(parts, road);
        AddPart(parts, area);
        AddPart(parts, FormatLandmark(landmark));

        AddPart(parts, city);
        parts.Add($"{state.Trim()} {pinCode.Trim()}".Trim());
        AddPart(parts, string.IsNullOrWhiteSpace(country) ? DefaultCountry : country);
        return string.Join(", ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    /// <summary>
    /// Door-level Indian addresses often fail map lookup, so geocoding tries broader queries next.
    /// City-only lookup is omitted because a city-centre pin is too coarse for nearby matching.
    /// </summary>
    public static IReadOnlyList<string> GeocodeQueries(
        string building,
        string? road,
        string area,
        string? landmark,
        string city,
        string state,
        string pinCode,
        string country)
    {
        var queries = new List<string>
        {
            Format(building, road, area, landmark, city, state, pinCode, country),
            Join(road, area, city, $"{state} {pinCode}".Trim(), country),
            Join(road, city, state, country),
            Join(pinCode, city, state, country),
            Join(area, city, $"{state} {pinCode}".Trim(), country),
            Join(area, city, state, country)
        };

        return queries
            .Where(query => !string.IsNullOrWhiteSpace(query))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static void Copy(IPostalAddress source, IPostalAddress target)
    {
        target.Country = source.Country;
        target.State = source.State;
        target.City = source.City;
        target.PinCode = source.PinCode;
        target.Area = source.Area;
        target.Road = source.Road;
        target.Building = source.Building;
        target.Landmark = source.Landmark;
        target.Address = source.Address;
    }

    private static string Join(params string?[] parts)
    {
        return string.Join(", ", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));
    }

    private static void AddPart(List<string> parts, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(value.Trim());
        }
    }

    private static string? FormatLandmark(string? landmark)
    {
        if (string.IsNullOrWhiteSpace(landmark))
        {
            return null;
        }

        var trimmed = landmark.Trim();
        return StartsWithNear(trimmed) ? trimmed : $"Near {trimmed}";
    }

    private static bool StartsWithNear(string landmark)
    {
        return landmark.StartsWith("Near", StringComparison.OrdinalIgnoreCase)
            && (landmark.Length == 4 || char.IsWhiteSpace(landmark[4]) || landmark[4] == ',');
    }

    [GeneratedRegex("^[1-9][0-9]{5}$")]
    private static partial Regex PinCodePattern();
}
