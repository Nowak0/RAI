using AutoMapper;
using MediatR;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Exceptions;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Application.Watchpoints.Commands;

public sealed record UpdateWatchpointCommand(
    Guid UserId,
    Guid WatchpointId,
    string CustomLabel,
    int DelayThresholdSeconds,
    IReadOnlyList<string>? FilteredLines) : IRequest<WatchpointDto>;

public sealed class UpdateWatchpointCommandHandler : IRequestHandler<UpdateWatchpointCommand, WatchpointDto>
{
    private readonly IWatchpointRepository _watchpointRepository;
    private readonly IMapper _mapper;

    public UpdateWatchpointCommandHandler(IWatchpointRepository watchpointRepository, IMapper mapper)
    {
        _watchpointRepository = watchpointRepository;
        _mapper = mapper;
    }

    public async Task<WatchpointDto> Handle(UpdateWatchpointCommand request, CancellationToken ct)
    {
        var watchpoint = await _watchpointRepository.FindByIdAsync(request.WatchpointId, ct);

        if (watchpoint is null || !watchpoint.BelongsTo(request.UserId))
        {
            throw new NotFoundException("Nie znaleziono punktu przesiadkowego.");
        }

        watchpoint.Rename(request.CustomLabel);
        watchpoint.ChangeDelayThreshold(new DelayThreshold(request.DelayThresholdSeconds));
        watchpoint.ChangeFilteredLines(request.FilteredLines);

        await _watchpointRepository.UpdateAsync(watchpoint, ct);

        return _mapper.Map<WatchpointDto>(watchpoint);
    }
}
