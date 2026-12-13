using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransitRadar.Api.ExceptionHandling;
using TransitRadar.Application.DTOs;
using TransitRadar.Application.Ztm.Queries;

namespace TransitRadar.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/ztm")]
[Produces("application/json")]
public sealed class ZtmController : ControllerBase
{
    private readonly ISender _mediator;

    public ZtmController(ISender mediator) => _mediator = mediator;

    [HttpGet("viewport")]
    [ProducesResponseType(typeof(MapViewportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetViewport(
        [FromQuery] double minLat,
        [FromQuery] double maxLat,
        [FromQuery] double minLon,
        [FromQuery] double maxLon,
        [FromQuery] bool includeVehicles = true,
        CancellationToken ct = default) =>
        Ok(await _mediator.Send(new GetMapViewportQuery(minLat, maxLat, minLon, maxLon, includeVehicles), ct));

    [HttpGet("stops/{stopId:int}/departures")]
    [ProducesResponseType(typeof(IReadOnlyList<DepartureDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetStopDepartures(int stopId, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetStopDeparturesQuery(stopId), ct));

    [HttpGet("vehicles/{vehicleId:int}")]
    [ProducesResponseType(typeof(VehicleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVehicle(int vehicleId, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetVehiclePositionQuery(vehicleId), ct));
}
