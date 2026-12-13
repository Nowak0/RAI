using Microsoft.AspNetCore.Mvc;

namespace TransitDesk.Web.Controllers;

public class ErrorsController : Controller
{
    public IActionResult Status(int? code)
    {
        var statusCode = code ?? Response.StatusCode;
        if (statusCode is < 400 or > 599)
        {
            statusCode = StatusCodes.Status500InternalServerError;
        }

        Response.StatusCode = statusCode;

        return statusCode switch
        {
            StatusCodes.Status404NotFound => View("NotFound"),
            StatusCodes.Status403Forbidden => View("Forbidden"),
            _ => View("Status", statusCode)
        };
    }
}