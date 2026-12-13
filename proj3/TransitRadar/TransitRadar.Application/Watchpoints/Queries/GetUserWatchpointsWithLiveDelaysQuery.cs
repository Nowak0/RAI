using AutoMapper;
using MediatR;
using TransitRadar.Application.Abstractions;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Exceptions;
using TransitRadar.Application.Ztm;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;

namespace TransitRadar.Application.Watchpoints.Queries;

public sealed record GetUserWatchpointsWithLiveDelaysQuery(Guid UserId) : IRequest<IReadOnlyList<WatchpointWithDeparturesDto>>;

public sealed class GetUserWatchpointsWithLiveDelaysQueryHandler
    : IRequestHandler<GetUserWatchpointsWithLiveDelaysQuery, IReadOnlyList<WatchpointWithDeparturesDto>>
{
    private readonly IWatchpointRepository _watchpointRepository;
    private readonly IZtmDataProvider _ztmDataProvider;
    private readonly IMapper _mapper;

    public GetUserWatchpointsWithLiveDelaysQueryHandler(
        IWatchpointRepository watchpointRepository,
        IZtmDataProvider ztmDataProvider,
        IMapper mapper)
    {
        _watchpointRepository = watchpointRepository;
        _ztmDataProvider = ztmDataProvider;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<WatchpointWithDeparturesDto>> Handle(
        GetUserWatchpointsWithLiveDelaysQuery request,
        CancellationToken ct)
    {
        var watchpoints = await _watchpointRepository.FindByUserAsync(request.UserId, ct);

        if (watchpoints.Count == 0)
        {
            return Array.Empty<WatchpointWithDeparturesDto>();
        }

        var stopNames = await LoadStopNamesAsync(ct);
        var results = await Task.WhenAll(watchpoints.Select(w => BuildLiveBoardAsync(w, stopNames, ct)));

        return results;
    }

    private async Task<WatchpointWithDeparturesDto> BuildLiveBoardAsync(
        Watchpoint watchpoint,
        IReadOnlyDictionary<int, string> stopNames,
        CancellationToken ct)
    {
        var board = _mapper.Map<WatchpointWithDeparturesDto>(watchpoint) with
        {
            StopName = stopNames.GetValueOrDefault(watchpoint.StopId)
        };

        IReadOnlyList<ZtmDeparture> departures;

        try
        {
            departures = await _ztmDataProvider.GetDeparturesAsync(watchpoint.StopId, ct);
        }
        catch (ExternalServiceUnavailableException)
        {
            return board;
        }

        var liveDepartures = departures
            .Where(d => watchpoint.IsLineObserved(d.RouteShortName))
            .Select(d => _mapper.Map<DepartureDto>(d) with
            {
                IsAlertExceeded = watchpoint.DelayThreshold.IsExceededBy(d.DelayInSeconds ?? 0)
            })
            .ToList();

        return board with
        {
            IsLiveDataAvailable = true,
            Departures = liveDepartures,
            AlertCount = liveDepartures.Count(d => d.IsAlertExceeded)
        };
    }

    private async Task<IReadOnlyDictionary<int, string>> LoadStopNamesAsync(CancellationToken ct)
    {
        try
        {
            var stops = await _ztmDataProvider.GetStopsAsync(ct);
            return stops
                .GroupBy(s => s.StopId)
                .ToDictionary(g => g.Key, g => g.First().StopName);
        }
        catch (ExternalServiceUnavailableException)
        {
            return new Dictionary<int, string>();
        }
    }
}
