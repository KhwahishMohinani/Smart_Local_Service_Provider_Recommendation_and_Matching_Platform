using SmartService.Domain.Addresses;

namespace SmartService.Tests.Addresses;

public sealed class PostalAddressTests
{
    [Fact]
    public void Format_JoinsStructuredFieldsIntoADisplayAddress()
    {
        var display = PostalAddress.Format(
            "12 Shanti Apartments",
            "Sardarpura Road",
            "Sardarpura",
            "Clock Tower",
            "Jodhpur",
            "Rajasthan",
            "342003",
            "India");

        Assert.Equal(
            "12 Shanti Apartments, Sardarpura Road, Sardarpura, Near Clock Tower, Jodhpur, Rajasthan 342003, India",
            display);
    }

    [Fact]
    public void Format_DoesNotRepeatNearWhenLandmarkAlreadyIncludesIt()
    {
        var display = PostalAddress.Format(
            "18 Demo House",
            string.Empty,
            "Sardarpura",
            "Near clock tower",
            "Jodhpur",
            "Rajasthan",
            "342001",
            "India");

        Assert.Equal(
            "18 Demo House, Sardarpura, Near clock tower, Jodhpur, Rajasthan 342001, India",
            display);
    }

    [Fact]
    public void TryCanonicalState_AcceptsKnownIndianStates()
    {
        Assert.True(PostalAddress.TryCanonicalState("rajasthan", out var state));
        Assert.Equal("Rajasthan", state);
        Assert.False(PostalAddress.TryCanonicalState("Atlantis", out _));
    }

    [Fact]
    public void GeocodeQueries_FallsBackFromDoorLevelToAreaAndCity()
    {
        var queries = PostalAddress.GeocodeQueries(
            "12 Shanti Apartments",
            "Sardarpura Road",
            "Sardarpura",
            "Clock Tower",
            "Jodhpur",
            "Rajasthan",
            "342003",
            "India");

        Assert.Equal(
            "12 Shanti Apartments, Sardarpura Road, Sardarpura, Near Clock Tower, Jodhpur, Rajasthan 342003, India",
            queries[0]);
        Assert.Contains("Sardarpura Road, Jodhpur, Rajasthan, India", queries);
        Assert.Contains("Sardarpura, Jodhpur, Rajasthan 342003, India", queries);
        Assert.Contains("342003, Jodhpur, Rajasthan, India", queries);
        Assert.True(
            Array.IndexOf(queries.ToArray(), "342003, Jodhpur, Rajasthan, India")
            < Array.IndexOf(queries.ToArray(), "Sardarpura, Jodhpur, Rajasthan 342003, India"));
        Assert.DoesNotContain("Jodhpur, Rajasthan, India", queries);
    }

    [Fact]
    public void IsValidPinCode_RequiresSixDigitsStartingFromOneToNine()
    {
        Assert.True(PostalAddress.IsValidPinCode("342001"));
        Assert.False(PostalAddress.IsValidPinCode("012345"));
        Assert.False(PostalAddress.IsValidPinCode("34200"));
    }
}
