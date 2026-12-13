using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransitRadar.Api.ExceptionHandling;
using TransitRadar.Api.Extensions;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Watchpoints.Commands;
using TransitRadar.Application.Watchpoints.Queries;

namespace TransitRadar.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/watchpoints")]
[Produces("application/json")]
public sealed class WatchpointsController : ControllerBase
{
    private readonly ISender _mediator;

    public WatchpointsController(ISender mediator) => _mediator = mediator;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WatchpointWithDeparturesDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetUserWatchpointsWithLiveDelaysQuery(User.GetUserId()), ct));

    [HttpPost]
    [ProducesResponseType(typeof(WatchpointDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateWatchpointRequestDto request, CancellationToken ct)
    {
        var created = await _mediator.Send(new CreateWatchpointCommand(
            User.GetUserId(),
            request.StopId,
            request.CustomLabel,
            request.DelayThresholdSeconds,
            request.FilteredLines,
            request.Lat,
            request.Lon), ct);

        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(WatchpointDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateWatchpointRequestDto request, CancellationToken ct) =>
        Ok(await _mediator.Send(new UpdateWatchpointCommand(
            User.GetUserId(),
            id,
            request.CustomLabel,
            request.DelayThresholdSeconds,
            request.FilteredLines), ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteWatchpointCommand(User.GetUserId(), id), ct);
        return NoContent();
    }
}
