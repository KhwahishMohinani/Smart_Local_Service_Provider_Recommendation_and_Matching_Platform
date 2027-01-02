using SmartService.Application.Addresses;

namespace SmartService.Tests.Addresses;

public sealed class GeocodeMatchRulesTests
{
    [Fact]
    public void IsAcceptable_RejectsCityCentreMatches()
    {
        var match = new GeocodeMatch(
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

        Assert.False(GeocodeMatchRules.IsAcceptable(match, JaipurAddress()));
        Assert.False(GeocodeMatchRules.IsPreciseEnough("city"));
        Assert.False(GeocodeMatchRules.IsPreciseEnough(string.Empty));
    }

    [Fact]
    public void IsAcceptable_AllowsNeighbourhoodMatchesInTheSameCity()
    {
        var match = new GeocodeMatch(
            26.929200m,
            75.703282m,
            "railway",
            "station",
            30,
            "Jaipur",
            "Rajasthan",
            "302001",
            "Kanak Pura",
            "Kanakpura, Jaipur, Rajasthan, India");

        Assert.True(GeocodeMatchRules.IsAcceptable(match, JaipurAddress()));
        Assert.True(GeocodeMatchRules.IsPreciseEnough("station"));
        Assert.True(GeocodeMatchRules.IsLocalEnough(match));
        Assert.True(GeocodeMatchRules.IsAcceptable(PinMatch(), JaipurAddress()));
        Assert.True(GeocodeMatchRules.CanReuseCoordinates(
            "Unnati Nilay, Kanakpura, Jaipur, Rajasthan 302034, India",
            "Unnati Nilay, Kanakpura, Jaipur, Rajasthan 302034, India",
            "station"));
    }

    [Fact]
    public void CanReuseCoordinates_RequiresAPreciseStoredPin()
    {
        Assert.False(GeocodeMatchRules.CanReuseCoordinates(
            "Same address",
            "Same address",
            string.Empty));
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
}
