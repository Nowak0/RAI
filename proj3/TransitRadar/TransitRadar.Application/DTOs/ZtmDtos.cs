namespace TransitRadar.Application.DTOs;

public sealed record StopDto(int StopId, string StopName, string? StopDesc, string? StopCode, double Lat, double Lon);

public sealed record VehicleDto(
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

public sealed record MapViewportDto(
    IReadOnlyList<StopDto> Stops,
    IReadOnlyList<VehicleDto> Vehicles,
    bool IsStopListTruncated,
    bool IsVehicleDataAvailable);

public sealed record DepartureDto(
    string Id,
    string RouteShortName,
    string Headsign,
    DateTime? TheoreticalTime,
    DateTime? EstimatedTime,
    int? DelayInSeconds,
    string? VehicleCode,
    int? VehicleId,
    string? Status,
    bool IsAlertExceeded);
