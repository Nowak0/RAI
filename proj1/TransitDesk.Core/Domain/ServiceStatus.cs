using System.ComponentModel.DataAnnotations;

namespace TransitDesk.Core.Domain;

public enum ServiceStatus
{
    [Display(Name = "W eksploatacji")]
    Active,

    [Display(Name = "W naprawie")]
    InMaintenance,

    [Display(Name = "Wycofany")]
    Withdrawn
}
