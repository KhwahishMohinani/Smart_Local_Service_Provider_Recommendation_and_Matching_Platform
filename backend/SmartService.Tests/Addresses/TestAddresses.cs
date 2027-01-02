using SmartService.Application.Addresses.Dtos;
using SmartService.Domain.Addresses;

namespace SmartService.Tests.Addresses;

internal static class TestAddresses
{
    public static PostalAddressRequest Ratanada { get; } = Create("Ratanada", "12 Test House");

    public static PostalAddressRequest Sardarpura { get; } = Create("Sardarpura", "18 Demo House");

    public static string RatanadaDisplay { get; } = Format(Ratanada);

    public static string SardarpuraDisplay { get; } = Format(Sardarpura);

    public static PostalAddressRequest Create(string area, string building, string pinCode = "342001")
    {
        return new PostalAddressRequest(
            "India",
            "Rajasthan",
            "Jodhpur",
            pinCode,
            area,
            string.Empty,
            building,
            string.Empty);
    }

    public static string Format(PostalAddressRequest address)
    {
        return PostalAddress.Format(
            address.Building ?? string.Empty,
            address.Road,
            address.Area ?? string.Empty,
            address.Landmark,
            address.City ?? string.Empty,
            address.State ?? string.Empty,
            address.PinCode ?? string.Empty,
            address.Country ?? PostalAddress.DefaultCountry);
    }
}
