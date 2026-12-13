using TransitRadar.Domain.Exceptions;

namespace TransitRadar.Domain.ValueObjects;

public sealed record GeoCoordinates
{
    public const double MinLat = 54.10;
    public const double MaxLat = 54.80;
    public const double MinLon = 18.20;
    public const double MaxLon = 19.00;

    public double Lat { get; }
    public double Lon { get; }

    public GeoCoordinates(double lat, double lon)
    {
        if (double.IsNaN(lat) || lat < MinLat || lat > MaxLat)
        {
            throw new DomainValidationException($"Szerokość geograficzna {lat} leży poza obszarem Trójmiasta ({MinLat}–{MaxLat}).");
        }

        if (double.IsNaN(lon) || lon < MinLon || lon > MaxLon)
        {
            throw new DomainValidationException($"Długość geograficzna {lon} leży poza obszarem Trójmiasta ({MinLon}–{MaxLon}).");
        }

        Lat = lat;
        Lon = lon;
    }
}
