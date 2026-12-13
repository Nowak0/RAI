using System.ComponentModel.DataAnnotations;

namespace ProjectDefense.Core.Entities;

public class StudentBan
{
    public int Id { get; set; }

    [Display(Name = "Student")]
    public string StudentId { get; set; } = string.Empty;

    public ApplicationUser? Student { get; set; }

    [Display(Name = "Lecturer")]
    public string BannedByLecturerId { get; set; } = string.Empty;

    public ApplicationUser? BannedByLecturer { get; set; }

    [Required(ErrorMessage = "RequiredField"), StringLength(500, ErrorMessage = "StringLengthField")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "BannedUntil")]
    public DateTime? BannedUntil { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}