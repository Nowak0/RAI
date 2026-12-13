namespace TransitRadar.Application.Ztm;

public sealed record ZtmStop(
    int StopId,
    string StopName,
    string? StopDesc,
    string? StopCode,
    double StopLat,
    double StopLon);

public sealed record ZtmVehicle(
    int VehicleId,
    string VehicleCode,
    string RouteShortName,
    string Headsign,
    double Lat,
    double Lon,
    int Speed,
    int Direction,
    int? Delay,
    DateTime? Generated);

public sealed record ZtmDeparture(
    string Id,
    string RouteShortName,
    string Headsign,
    DateTime? TheoreticalTime,
    DateTime? EstimatedTime,
    int? DelayInSeconds,
    string? VehicleCode,
    int? VehicleId,
    string? Status);
