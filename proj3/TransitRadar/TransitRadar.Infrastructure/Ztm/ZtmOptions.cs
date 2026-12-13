namespace TransitRadar.Infrastructure.Ztm;

public sealed class ZtmOptions
{
    public const string SectionName = "Ztm";
    public const string DatePlaceholder = "{date}";
    public const string StopIdPlaceholder = "{stopId}";

    public string[] StopsUrls { get; set; } =
    {
        "https://ckan.multimediagdansk.pl/dataset/c24aa637-3619-4dc2-a171-a23eec8f2172/resource/4c4025f0-01bf-41f7-a39f-d156d201b82b/download/stops.json",
        "https://ckan2.multimediagdansk.pl/stops?date={date}"
    };

    public string[] DeparturesUrls { get; set; } =
    {
        "https://ckan2.multimediagdansk.pl/delays?stopId={stopId}",
        "https://ckan2.multimediagdansk.pl/departures?stopId={stopId}"
    };

    public string GpsPositionsUrl { get; set; } = "https://ckan2.multimediagdansk.pl/gpsPositions?v=2";

    public int StopsCacheHours { get; set; } = 24;
    public int GpsCacheSeconds { get; set; } = 15;
    public int DeparturesCacheSeconds { get; set; } = 15;
    public int RequestTimeoutSeconds { get; set; } = 10;
    public string StopsFileCachePath { get; set; } = "cache/stops.json";
}
