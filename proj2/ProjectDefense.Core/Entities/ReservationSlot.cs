using System.ComponentModel.DataAnnotations;

namespace ProjectDefense.Core.Entities;

public class ReservationSlot
{
    public int Id { get; set; }

    public int LecturerAvailabilityId { get; set; }

    public LecturerAvailability? LecturerAvailability { get; set; }

    [Display(Name = "StartTime")]
    public DateTime StartTime { get; set; }

    [Display(Name = "EndTime")]
    public DateTime EndTime { get; set; }

    [Display(Name = "IsBlockedByLecturer")]
    public bool IsBlockedByLecturer { get; set; }

    [Display(Name = "Student")]
    public string? StudentId { get; set; }

    public ApplicationUser? Student { get; set; }
}