using FluentAssertions;
using Microsoft.AspNetCore.Routing;
using TransitDesk.Web.Routing.Constraints;

namespace TransitDesk.Tests;

public class FleetSideNumberConstraintTests
{
    private const string RouteKey = "sideNumber";
    private readonly FleetSideNumberConstraint _constraint = new();

    [Theory]
    [InlineData("1000")]
    [InlineData("2072")]
    [InlineData("9999")]
    [InlineData(2072)]
    public void Match_ValueWithinFleetRange_ReturnsTrue(object rawValue)
    {
        Match(rawValue).Should().BeTrue();
    }

    [Theory]
    [InlineData("999")]
    [InlineData("10000")]
    [InlineData("abc")]
    [InlineData("-1000")]
    [InlineData("")]
    [InlineData(null)]
    public void Match_ValueOutsideFleetRange_ReturnsFalse(object? rawValue)
    {
        Match(rawValue).Should().BeFalse();
    }

    [Fact]
    public void Match_MissingRouteValue_ReturnsFalse()
    {
        var result = _constraint.Match(null, null, RouteKey, new RouteValueDictionary(),
            RouteDirection.IncomingRequest);
        
        result.Should().BeFalse();
    }

    private bool Match(object? rawValue)
    {
        var values = new RouteValueDictionary{ [RouteKey] = rawValue };
        return _constraint.Match(null, null, RouteKey, values, RouteDirection.IncomingRequest);
    }
}