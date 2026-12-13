using Microsoft.AspNetCore.Diagnostics;
using TransitRadar.Application.Exceptions;
using TransitRadar.Domain.Exceptions;

namespace TransitRadar.Api.ExceptionHandling;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var statusCode = exception switch
        {
            DomainValidationException or RequestValidationException => StatusCodes.Status400BadRequest,
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            ExternalServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Nieobsłużony wyjątek podczas przetwarzania {Path}.", httpContext.Request.Path);
        }

        var message = statusCode == StatusCodes.Status500InternalServerError
            ? "Wystąpił nieoczekiwany błąd serwera."
            : exception.Message;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ApiError(message, statusCode), ct);

        return true;
    }
}

public sealed record ApiError(string Error, int Status);
