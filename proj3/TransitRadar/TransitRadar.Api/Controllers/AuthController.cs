using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TransitRadar.Api.ExceptionHandling;
using TransitRadar.Application.Auth.Commands;
using TransitRadar.Application.DTOs;

namespace TransitRadar.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly ISender _mediator;

    public AuthController(ISender mediator) => _mediator = mediator;

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] AuthRequestDto request, CancellationToken ct)
    {
        var user = await _mediator.Send(new RegisterUserCommand(request.Login, request.Password), ct);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] AuthRequestDto request, CancellationToken ct)
    {
        var result = await _mediator.Send(new LoginUserCommand(request.Login, request.Password), ct);

        return result is null
            ? Unauthorized(new ApiError("Niepoprawny login lub hasło.", StatusCodes.Status401Unauthorized))
            : Ok(result);
    }
}
