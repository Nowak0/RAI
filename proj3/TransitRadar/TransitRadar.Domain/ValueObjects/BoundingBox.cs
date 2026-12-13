using TransitRadar.Domain.Exceptions;

namespace TransitRadar.Domain.ValueObjects;

public sealed record BoundingBox
{
    public double MinLat { get; }
    public double MaxLat { get; }
    public double MinLon { get; }
    public double MaxLon { get; }

    public BoundingBox(double minLat, double maxLat, double minLon, double maxLon)
    {
        if (minLat < -90 || maxLat > 90 || minLon < -180 || maxLon > 180)
        {
            throw new DomainValidationException("Współrzędne prostokąta wykraczają poza zakres geograficzny.");
        }

        if (minLat > maxLat || minLon > maxLon)
        {
            throw new DomainValidationException("Wartości minimalne prostokąta nie mogą być większe od maksymalnych.");
        }

        MinLat = minLat;
        MaxLat = maxLat;
        MinLon = minLon;
        MaxLon = maxLon;
    }

    public bool Contains(double lat, double lon) =>
        MinLat <= lat && lat <= MaxLat && MinLon <= lon && lon <= MaxLon;
}
