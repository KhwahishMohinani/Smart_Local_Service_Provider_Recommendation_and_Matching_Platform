using SmartService.Application.Addresses.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Addresses;

namespace SmartService.Application.Addresses;

internal static class PostalAddressRules
{
    public static PostalAddressValues Normalize(PostalAddressRequest? request)
    {
        if (request is null)
        {
            throw new RequestValidationException("Address is required.");
        }

        var state = RequireText(request.State, PostalAddress.StateMaxLength, "State");
        if (!PostalAddress.TryCanonicalState(state, out var canonicalState))
        {
            throw new RequestValidationException("Select a valid Indian state or union territory.");
        }

        var city = RequireText(request.City, PostalAddress.CityMaxLength, "City");
        var pinCode = RequireText(request.PinCode, PostalAddress.PinCodeLength, "PIN code");
        if (!PostalAddress.IsValidPinCode(pinCode))
        {
            throw new RequestValidationException("Enter a valid 6-digit PIN code.");
        }

        var area = RequireText(request.Area, PostalAddress.AreaMaxLength, "Area");
        var building = RequireText(request.Building, PostalAddress.BuildingMaxLength, "Building");
        var road = OptionalText(request.Road, PostalAddress.RoadMaxLength, "Road");
        var landmark = OptionalText(request.Landmark, PostalAddress.LandmarkMaxLength, "Landmark");
        var country = PostalAddress.DefaultCountry;
        var displayAddress = PostalAddress.Format(building, road, area, landmark, city, canonicalState, pinCode, country);

        if (displayAddress.Length > PostalAddress.AddressMaxLength)
        {
            throw new RequestValidationException("Address is too long.");
        }

        return new PostalAddressValues(
            country,
            canonicalState,
            city,
            pinCode,
            area,
            road,
            building,
            landmark,
            displayAddress);
    }

    public static void Apply(IPostalAddress target, PostalAddressValues values)
    {
        target.Country = values.Country;
        target.State = values.State;
        target.City = values.City;
        target.PinCode = values.PinCode;
        target.Area = values.Area;
        target.Road = values.Road;
        target.Building = values.Building;
        target.Landmark = values.Landmark;
        target.Address = values.DisplayAddress;
    }

    public static PostalAddressResponse ToResponse(IPostalAddress address)
    {
        return new PostalAddressResponse(
            string.IsNullOrWhiteSpace(address.Country) ? PostalAddress.DefaultCountry : address.Country,
            address.State,
            address.City,
            address.PinCode,
            address.Area,
            address.Road,
            address.Building,
            address.Landmark);
    }

    public static bool IsBlank(PostalAddressRequest? request)
    {
        return request is null
            || (string.IsNullOrWhiteSpace(request.State)
                && string.IsNullOrWhiteSpace(request.City)
                && string.IsNullOrWhiteSpace(request.PinCode)
                && string.IsNullOrWhiteSpace(request.Area)
                && string.IsNullOrWhiteSpace(request.Road)
                && string.IsNullOrWhiteSpace(request.Building)
                && string.IsNullOrWhiteSpace(request.Landmark));
    }

    public static PostalAddressValues Empty()
    {
        return new PostalAddressValues(
            PostalAddress.DefaultCountry,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty);
    }

    private static string RequireText(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new RequestValidationException($"{fieldName} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new RequestValidationException($"{fieldName} must be {maxLength} characters or fewer.");
        }

        return trimmed;
    }

    private static string OptionalText(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new RequestValidationException($"{fieldName} must be {maxLength} characters or fewer.");
        }

        return trimmed;
    }
}

internal sealed record PostalAddressValues(
    string Country,
    string State,
    string City,
    string PinCode,
    string Area,
    string Road,
    string Building,
    string Landmark,
    string DisplayAddress);
