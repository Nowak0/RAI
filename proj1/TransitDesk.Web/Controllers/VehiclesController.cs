using Microsoft.AspNetCore.Mvc;
using TransitDesk.Core.Domain;
using TransitDesk.Core.Repository;
using TransitDesk.Web.ViewModels;
using TransitDesk.Web.Extensions;

namespace TransitDesk.Web.Controllers;

public class VehiclesController : Controller
{
    private readonly IVehicleRepository _repository;

    public VehiclesController(IVehicleRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(_repository.GetAll());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new VehicleViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(VehicleViewModel model)
    {
        if(!ModelState.IsValid)
        {
            return View(model);
        }

        var vehicle = new Vehicle
        {
            SideNumber = model.SideNumber,
            ModelName = model.ModelName,
            DepotName = model.DepotName,
            TractionType = model.TractionType,
            ProductionYear = model.ProductionYear,
            Capacity = model.Capacity,
            IsLowFloor = model.IsLowFloor,
            ServiceStatus = model.ServiceStatus
        };

        if (!_repository.TryAdd(vehicle))
        {
            ModelState.AddModelError(string.Empty, $"Pojazd o numerze bocznym {model.SideNumber} już istnieje");
            return View(model);
        }

        TempData["SuccessMessage"] = $"Pojazd nr {vehicle.SideNumber} został dodany do ewidencji floty";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddVehicleToWatchlist(int sideNumber)
    {
        if(_repository.FindBySideNumber(sideNumber) is null)
        {
            return NotFound();
        }
        
        var watchList = HttpContext.Session.GetObject<List<int>>(SessionKeys.Watchlist) ?? new List<int>();
        if (!watchList.Contains(sideNumber))
        {
            watchList.Add(sideNumber);
            HttpContext.Session.SetObject(SessionKeys.Watchlist, watchList);
        }

        TempData["SuccessMessage"] = $"Pojazd nr {sideNumber} znajduje sie na liscie pojazdow";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult DepotFleetList(string depotName, TractionType? tractionType)
    {
        if (!ModelState.IsValid)
        {
            return NotFound();
        }
        
        var vehicles = _repository.GetByDepot(depotName, tractionType);
        return View(new DepotFleetViewModel(depotName, tractionType, vehicles));
    }

    [HttpGet("pojazd/{sideNumber:fleetSideNo}")]
    public IActionResult Details(int sideNumber)
    {
        var vehicle = _repository.FindBySideNumber(sideNumber);
        return vehicle is null ? NotFound() : View(vehicle);
    }
}