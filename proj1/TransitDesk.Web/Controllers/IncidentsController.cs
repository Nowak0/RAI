using Microsoft.AspNetCore.Mvc;
using TransitDesk.Core.Domain;
using TransitDesk.Core.Repository;
using TransitDesk.Web.Services;
using TransitDesk.Web.ViewModels;

namespace TransitDesk.Web.Controllers;

public class IncidentsController : Controller
{
    private const string VehicleUnavailableMessage = "Pojazd o podanym numerze nie istnieje lub jest wycofany.";
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IIncidentRepository _incidentRepository;
    private readonly IAttachmentStorage _attachmentStorage;

    public IncidentsController(IVehicleRepository vehicleRepository, IIncidentRepository incidentRepository, IAttachmentStorage attachmentStorage)
    {
        _vehicleRepository = vehicleRepository;
        _incidentRepository = incidentRepository;
        _attachmentStorage = attachmentStorage;
    }

    [HttpGet]
    public IActionResult Create()
    {
        var now = DateTime.Now;
        var model = new IncidentReportViewModel()
        {
            OccurredAt = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        IncidentReportViewModel model,
        IFormFile? attachmentFile,
        CancellationToken cancellationToken)
    {
        if (!IsVehicleAvailable(model.VehicleSideNumber))
        {
            ModelState.AddModelError(nameof(model.VehicleSideNumber), VehicleUnavailableMessage);
        }

        if (attachmentFile != null && attachmentFile.Length > 0)
        {
            var attachmentError = _attachmentStorage.Validate(attachmentFile);
            if (attachmentError != null)
            {
                ModelState.AddModelError(nameof(attachmentFile), attachmentError);
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        
        string? attachmentFileName = null;
        if (attachmentFile != null && attachmentFile.Length > 0)
        {
            attachmentFileName = await _attachmentStorage.SaveAsync(attachmentFile, cancellationToken);
        }
        
        _incidentRepository.Add(new IncidentReport
        {
            LineNumber = model.LineNumber,
            VehicleSideNumber = model.VehicleSideNumber,
            Description = model.Description,
            OccurredAt = model.OccurredAt,
            AttachmentFileName = attachmentFileName
        });

        TempData["SuccessMessage"] =
            $"Zgłoszenie incydentu na linii {model.LineNumber} (pojazd nr {model.VehicleSideNumber}) zostało zapisane.";
        return RedirectToAction(nameof(VehiclesController.Index), "Vehicles");
    }

    [HttpGet]
    public IActionResult VerifyVehicleAvailable(int vehicleSideNumber)
    {
        if (!IsVehicleAvailable(vehicleSideNumber))
        {
            return Json($"Pojazd nr {vehicleSideNumber} nie istnieje w ewidencji lub jest wycofany.");
        }

        return Json(true);
    }

    private bool IsVehicleAvailable(int sideNumber)
    {
        var vehicle = _vehicleRepository.FindBySideNumber(sideNumber);
        return vehicle != null && vehicle.ServiceStatus != ServiceStatus.Withdrawn;
    }
}