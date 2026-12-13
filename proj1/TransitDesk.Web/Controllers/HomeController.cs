using Microsoft.AspNetCore.Mvc;

namespace TransitDesk.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
    
    public IActionResult Restricted()
    {
        return StatusCode(StatusCodes.Status403Forbidden);
    }
}
