using System.Globalization;
using System.Text.Json;
using TransitRadar.Application.Ztm;

namespace TransitRadar.Infrastructure.Ztm;

public static class ZtmJsonParser
{
    public static IReadOnlyList<ZtmStop> ParseStops(JsonElement root)
    {
        var stopsArray = FindStopsArray(root);

        if (stopsArray is null)
        {
            throw new JsonException("Odpowiedź ZTM nie zawiera kolekcji 'stops'.");
        }

        return stopsArray.Value.EnumerateArray()
            .Select(TryParseStop)
            .OfType<ZtmStop>()
            .GroupBy(s => s.StopId)
            .Select(g => g.First())
            .ToList();
    }

    public static IReadOnlyList<ZtmVehicle> ParseVehicles(JsonElement root)
    {
        if (!root.TryGetProperty("vehicles", out var vehicles) || vehicles.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Odpowiedź ZTM nie zawiera kolekcji 'vehicles'.");
        }

        return vehicles.EnumerateArray()
            .Select(TryParseVehicle)
            .OfType<ZtmVehicle>()
            .ToList();
    }

    public static IReadOnlyList<ZtmDeparture> ParseDepartures(JsonElement root)
    {
        var departures = root.TryGetProperty("delay", out var delay) && delay.ValueKind == JsonValueKind.Array
            ? delay
            : root.TryGetProperty("departures", out var dep) && dep.ValueKind == JsonValueKind.Array
                ? dep
                : throw new JsonException("Odpowiedź ZTM nie zawiera kolekcji 'delay' ani 'departures'.");

        return departures.EnumerateArray()
            .Select(TryParseDeparture)
            .OfType<ZtmDeparture>()
            .OrderBy(d => d.EstimatedTime ?? d.TheoreticalTime ?? DateTime.MaxValue)
            .ToList();
    }

    private static JsonElement? FindStopsArray(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (root.TryGetProperty("stops", out var flatStops) && flatStops.ValueKind == JsonValueKind.Array)
        {
            return flatStops;
        }

        foreach (var dataset in root.EnumerateObject())
        {
            if (dataset.Value.ValueKind == JsonValueKind.Object &&
                dataset.Value.TryGetProperty("stops", out var datedStops) &&
                datedStops.ValueKind == JsonValueKind.Array)
            {
                return datedStops;
            }
        }

        return null;
    }

    private static ZtmStop? TryParseStop(JsonElement element)
    {
        var stopId = ReadInt(element, "stopId");
        var lat = ReadDouble(element, "stopLat");
        var lon = ReadDouble(element, "stopLon");

        if (stopId is null || lat is null || lon is null)
        {
            return null;
        }

        var name = ReadString(element, "stopName") ?? ReadString(element, "stopDesc") ?? stopId.Value.ToString(CultureInfo.InvariantCulture);

        return new ZtmStop(stopId.Value, name, ReadString(element, "stopDesc"), ReadString(element, "stopCode"), lat.Value, lon.Value);
    }

    private static ZtmVehicle? TryParseVehicle(JsonElement element)
    {
        var vehicleId = ReadInt(element, "vehicleId");
        var lat = ReadDouble(element, "lat");
        var lon = ReadDouble(element, "lon");

        if (vehicleId is null || lat is null || lon is null)
        {
            return null;
        }

        return new ZtmVehicle(
            vehicleId.Value,
            ReadString(element, "vehicleCode") ?? vehicleId.Value.ToString(CultureInfo.InvariantCulture),
            ReadString(element, "routeShortName") ?? ReadString(element, "routeId") ?? "?",
            ReadString(element, "headsign") ?? string.Empty,
            lat.Value,
            lon.Value,
            ReadInt(element, "speed") ?? 0,
            ReadInt(element, "direction") ?? 0,
            ReadInt(element, "delay"),
            ReadDateTime(element, "generated"));
    }

    private static ZtmDeparture? TryParseDeparture(JsonElement element)
    {
        var routeShortName = ReadString(element, "routeShortName") ?? ReadString(element, "routeId");

        if (routeShortName is null)
        {
            return null;
        }

        var theoretical = ReadDateTime(element, "theoreticalTime");
        var id = ReadString(element, "id") ?? $"{routeShortName}-{theoretical:O}";

        return new ZtmDeparture(
            id,
            routeShortName,
            ReadString(element, "headsign") ?? string.Empty,
            theoretical,
            ReadDateTime(element, "estimatedTime"),
            ReadInt(element, "delayInSeconds"),
            ReadString(element, "vehicleCode"),
            ReadInt(element, "vehicleId"),
            ReadString(element, "status"));
    }

    private static string? ReadString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => string.IsNullOrWhiteSpace(value.GetString()) ? null : value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null
        };
    }

    private static int? ReadInt(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var number) => number,
            JsonValueKind.Number when value.TryGetDouble(out var real) => (int)Math.Round(real),
            JsonValueKind.String when int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null
        };
    }

    private static double? ReadDouble(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null
        };
    }

    private static DateTime? ReadDateTime(JsonElement element, string name)
    {
        var raw = ReadString(element, name);

        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed.UtcDateTime
            : null;
    }
}
