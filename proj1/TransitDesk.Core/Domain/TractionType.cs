using System.ComponentModel.DataAnnotations;

namespace TransitDesk.Core.Domain;

public enum TractionType
{
    [Display(Name = "Autobus")]
    Bus,

    [Display(Name = "Tramwaj")]
    Tram
}
