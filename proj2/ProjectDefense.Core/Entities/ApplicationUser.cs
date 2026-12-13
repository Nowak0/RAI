using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ProjectDefense.Core.Entities;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "RequiredField"), StringLength(100, ErrorMessage = "StringLengthField")]
    [Display(Name = "FullName")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "StringLengthField")]
    [Display(Name = "StudentIndexNumber")]
    public string? StudentIndexNumber { get; set; }

    [Display(Name = "IsBanned")]
    public bool IsBanned { get; set; }
}