using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Exceptions;
using TransitRadar.Application.Ztm;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Application.Ztm.Queries;

public sealed record GetMapViewportQuery(
    double MinLat,
    double MaxLat,
    double MinLon,
    double MaxLon,
    bool IncludeVehicles = true) : IRequest<MapViewportDto>;

public sealed class GetMapViewportQueryHandler : IRequestHandler<GetMapViewportQuery, MapViewportDto>
{
    public const int MaxStopsPerViewport = 1500;

    private readonly IZtmDataProvider _ztmDataProvider;
    private readonly IMapper _mapper;

    public GetMapViewportQueryHandler(IZtmDataProvider ztmDataProvider, IMapper mapper)
    {
        _ztmDataProvider = ztmDataProvider;
        _mapper = mapper;
    }

    public async Task<MapViewportDto> Handle(GetMapViewportQuery request, CancellationToken ct)
    {
        var boundingBox = new BoundingBox(request.MinLat, request.MaxLat, request.MinLon, request.MaxLon);

        var stops = await _ztmDataProvider.GetStopsAsync(ct);
        var stopsInView = FilterStops(stops, boundingBox);

        var (vehiclesInView, vehiclesAvailable) = request.IncludeVehicles
            ? await LoadVehiclesAsync(boundingBox, ct)
            : (Array.Empty<ZtmVehicle>(), true);

        return new MapViewportDto(
            _mapper.Map<List<StopDto>>(stopsInView.Take(MaxStopsPerViewport)),
            _mapper.Map<List<VehicleDto>>(vehiclesInView),
            stopsInView.Count > MaxStopsPerViewport,
            vehiclesAvailable);
    }

    public static IReadOnlyList<ZtmStop> FilterStops(IEnumerable<ZtmStop> stops, BoundingBox boundingBox) =>
        stops.Where(s => boundingBox.Contains(s.StopLat, s.StopLon)).ToList();

    public static IReadOnlyList<ZtmVehicle> FilterVehicles(IEnumerable<ZtmVehicle> vehicles, BoundingBox boundingBox) =>
        vehicles.Where(v => boundingBox.Contains(v.Lat, v.Lon)).ToList();

    private async Task<(IReadOnlyList<ZtmVehicle> Vehicles, bool IsAvailable)> LoadVehiclesAsync(
        BoundingBox boundingBox,
        CancellationToken ct)
    {
        try
        {
            var vehicles = await _ztmDataProvider.GetVehiclesAsync(ct);
            return (FilterVehicles(vehicles, boundingBox), true);
        }
        catch (ExternalServiceUnavailableException)
        {
            return (Array.Empty<ZtmVehicle>(), false);
        }
    }
}
