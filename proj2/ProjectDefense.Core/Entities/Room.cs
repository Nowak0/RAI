using System.ComponentModel.DataAnnotations;

namespace ProjectDefense.Core.Entities;

public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "RequiredField"), StringLength(100, ErrorMessage = "StringLengthField")]
    [Display(Name = "RoomName")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "RequiredField"), StringLength(20, ErrorMessage = "StringLengthField")]
    [Display(Name = "RoomNumber")]
    public string RoomNumber { get; set; } = string.Empty;

    [Range(1, 500, ErrorMessage = "RangeField")]
    [Display(Name = "WorkstationsCount")]
    public int WorkstationsCount { get; set; }

    public ICollection<LecturerAvailability> Availabilities { get; set; } = new List<LecturerAvailability>();
}