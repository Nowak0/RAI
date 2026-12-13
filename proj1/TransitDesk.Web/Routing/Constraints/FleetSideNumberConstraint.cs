using System.Globalization;

namespace TransitDesk.Web.Routing.Constraints;

public class FleetSideNumberConstraint : IRouteConstraint
{
    private const int MinSideNumber = 1000;
    private const int MaxSideNumber = 9999;

    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        if (!values.TryGetValue(routeKey, out var rawValue) || rawValue is null)
        {
            return false;
        }
        
        var text = Convert.ToString(rawValue, CultureInfo.InvariantCulture);
        
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var sideNumber)
            && sideNumber is >= MinSideNumber and <= MaxSideNumber;
    }
}