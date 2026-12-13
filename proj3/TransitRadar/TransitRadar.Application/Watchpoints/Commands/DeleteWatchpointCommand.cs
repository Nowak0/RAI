using MediatR;
using TransitRadar.Application.Exceptions;
using TransitRadar.Domain.Interfaces;

namespace TransitRadar.Application.Watchpoints.Commands;

public sealed record DeleteWatchpointCommand(Guid UserId, Guid WatchpointId) : IRequest;

public sealed class DeleteWatchpointCommandHandler : IRequestHandler<DeleteWatchpointCommand>
{
    private readonly IWatchpointRepository _watchpointRepository;

    public DeleteWatchpointCommandHandler(IWatchpointRepository watchpointRepository)
    {
        _watchpointRepository = watchpointRepository;
    }

    public async Task Handle(DeleteWatchpointCommand request, CancellationToken ct)
    {
        var watchpoint = await _watchpointRepository.FindByIdAsync(request.WatchpointId, ct);

        if (watchpoint is null || !watchpoint.BelongsTo(request.UserId))
        {
            throw new NotFoundException("Nie znaleziono punktu przesiadkowego.");
        }

        await _watchpointRepository.DeleteAsync(watchpoint, ct);
    }
}
