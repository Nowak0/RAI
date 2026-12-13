using System.ComponentModel.DataAnnotations;
using TransitDesk.Core.Domain;

namespace TransitDesk.Web.ViewModels;

public class VehicleViewModel
{
    [Display(Name = "Numer boczny")]
    [Range(1000, 9999, ErrorMessage = "Numer boczny musi mieścić się w zakresie 1000-9999")]
    public int SideNumber { get; set; }
    
    [Display(Name = "Model pojazdu")]
    [Required(ErrorMessage = "Podaj model pojazdu.")]
    public string ModelName { get; set; } = string.Empty;

    [Display(Name = "Zajezdnia")]
    [Required(ErrorMessage = "Podaj nazwę zajezdni.")]
    public string DepotName { get; set; } = string.Empty;

    [Display(Name = "Rodzaj trakcji")]
    public TractionType TractionType { get; set; }

    [Display(Name = "Rok produkcji")]
    [Range(1950, 2100, ErrorMessage = "Rok produkcji musi mieścić się w zakresie 1950–2100.")]
    public int ProductionYear { get; set; }

    [Display(Name = "Pojemność (liczba pasażerów)")]
    [Range(1, 500, ErrorMessage = "Pojemność musi mieścić się w zakresie 1–500.")]
    public int Capacity { get; set; }

    [Display(Name = "Pojazd niskopodłogowy")]
    public bool IsLowFloor { get; set; }

    [Display(Name = "Status eksploatacji")]
    public ServiceStatus ServiceStatus { get; set; }
}