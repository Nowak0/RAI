using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TransitDesk.Web.Validation;

namespace TransitDesk.Web.ViewModels;

public class IncidentReportViewModel
{
    [Display(Name="Numer linii")]
    [Required(ErrorMessage="Podaj numer linii")]
    [RegularExpression("^[A-Za-z0-9]{1,4}$", ErrorMessage = "Numer linii to od 1 do 4 znaków")]
    public string LineNumber { get; set; } = string.Empty;
    
    [Display(Name="Numer boczny pojazdu")]
    [Required(ErrorMessage="Podaj numer boczny pojazdu")]
    [Remote(action: "VerifyVehicleAvailable", controller:"Incidents", ErrorMessage = "Pojazd o podanym numerze nie istnieje lub jest wycofany")]
    public int VehicleSideNumber { get; set; }
    
    [Display(Name = "Opis zdarzenia")]
    [Required(ErrorMessage = "Podaj opis zdarzenia")]
    [StringLength(500, MinimumLength = 20, ErrorMessage = "Opis musi mieć od 20 do 500 znaków")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Data i godzina zdarzenia")]
    [Required(ErrorMessage = "Podaj datę i godzinę zdarzenia")]
    [DataType(DataType.DateTime)]
    [NotInFuture(ErrorMessage = "Data zdarzenia nie może być z przyszłości")]
    public DateTime OccurredAt { get; set; }
}