namespace TransitRadar.Application.DTOs;

public sealed record CreateWatchpointRequestDto(
    int StopId,
    string CustomLabel,
    int DelayThresholdSeconds,
    IReadOnlyList<string>? FilteredLines,
    double? Lat,
    double? Lon);

public sealed record UpdateWatchpointRequestDto(
    string CustomLabel,
    int DelayThresholdSeconds,
    IReadOnlyList<string>? FilteredLines);

public sealed record WatchpointDto(
    Guid Id,
    int StopId,
    string CustomLabel,
    double Lat,
    double Lon,
    int DelayThresholdSeconds,
    IReadOnlyList<string> FilteredLines,
    DateTime CreatedAt);

public sealed record WatchpointWithDeparturesDto(
    Guid Id,
    int StopId,
    string? StopName,
    string CustomLabel,
    double Lat,
    double Lon,
    int DelayThresholdSeconds,
    IReadOnlyList<string> FilteredLines,
    bool IsLiveDataAvailable,
    int AlertCount,
    IReadOnlyList<DepartureDto> Departures);
