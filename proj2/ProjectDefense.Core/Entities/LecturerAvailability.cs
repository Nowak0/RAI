using System.ComponentModel.DataAnnotations;

namespace ProjectDefense.Core.Entities;

public class LecturerAvailability
{
    public int Id { get; set; }

    [Display(Name = "Lecturer")]
    public string LecturerId { get; set; } = string.Empty;

    public ApplicationUser? Lecturer { get; set; }

    [Required(ErrorMessage = "RequiredField")]
    [Display(Name = "Room")]
    public int RoomId { get; set; }

    public Room? Room { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "StartDate")]
    public DateTime StartDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "EndDate")]
    public DateTime EndDate { get; set; }

    [Display(Name = "DailyStartTime")]
    public TimeOnly DailyStartTime { get; set; }

    [Display(Name = "DailyEndTime")]
    public TimeOnly DailyEndTime { get; set; }

    [Range(5, 180, ErrorMessage = "RangeField")]
    [Display(Name = "SlotDurationMinutes")]
    public int SlotDurationMinutes { get; set; } = 15;

    public ICollection<ReservationSlot> Slots { get; set; } = new List<ReservationSlot>();
}