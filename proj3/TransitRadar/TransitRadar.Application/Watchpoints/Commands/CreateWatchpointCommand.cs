using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Exceptions;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Application.Watchpoints.Commands;

public sealed record CreateWatchpointCommand(
    Guid UserId,
    int StopId,
    string CustomLabel,
    int DelayThresholdSeconds,
    IReadOnlyList<string>? FilteredLines,
    double? Lat,
    double? Lon) : IRequest<WatchpointDto>;

public sealed class CreateWatchpointCommandHandler : IRequestHandler<CreateWatchpointCommand, WatchpointDto>
{
    private readonly IWatchpointRepository _watchpointRepository;
    private readonly IZtmDataProvider _ztmDataProvider;
    private readonly IMapper _mapper;

    public CreateWatchpointCommandHandler(
        IWatchpointRepository watchpointRepository,
        IZtmDataProvider ztmDataProvider,
        IMapper mapper)
    {
        _watchpointRepository = watchpointRepository;
        _ztmDataProvider = ztmDataProvider;
        _mapper = mapper;
    }

    public async Task<WatchpointDto> Handle(CreateWatchpointCommand request, CancellationToken ct)
    {
        var existing = await _watchpointRepository.FindByUserAsync(request.UserId, ct);

        if (existing.Any(w => w.StopId == request.StopId))
        {
            throw new ConflictException($"Przystanek {request.StopId} jest już na liście obserwowanych.");
        }

        var coordinates = await ResolveCoordinatesAsync(request, ct);

        var watchpoint = new Watchpoint(
            Guid.NewGuid(),
            request.UserId,
            request.StopId,
            request.CustomLabel,
            coordinates,
            new DelayThreshold(request.DelayThresholdSeconds),
            request.FilteredLines);

        await _watchpointRepository.AddAsync(watchpoint, ct);

        return _mapper.Map<WatchpointDto>(watchpoint);
    }

    private async Task<GeoCoordinates> ResolveCoordinatesAsync(CreateWatchpointCommand request, CancellationToken ct)
    {
        try
        {
            var stops = await _ztmDataProvider.GetStopsAsync(ct);
            var stop = stops.FirstOrDefault(s => s.StopId == request.StopId)
                ?? throw new NotFoundException($"Przystanek o identyfikatorze {request.StopId} nie istnieje w słowniku ZTM.");

            return new GeoCoordinates(stop.StopLat, stop.StopLon);
        }
        catch (ExternalServiceUnavailableException) when (request.Lat.HasValue && request.Lon.HasValue)
        {
            return new GeoCoordinates(request.Lat.Value, request.Lon.Value);
        }
    }
}
