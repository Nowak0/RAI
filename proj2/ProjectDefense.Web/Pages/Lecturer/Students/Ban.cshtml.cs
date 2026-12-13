using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;

namespace ProjectDefense.Web.Pages.Lecturer.Students;

public class BanModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IReservationService _reservationService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public BanModel(UserManager<ApplicationUser> userManager, IReservationService reservationService, IStringLocalizer<SharedResource> localizer)
    {
        _userManager = userManager;
        _reservationService = reservationService;
        _localizer = localizer;
    }

    public ApplicationUser Student { get; set; } = default!;

    [BindProperty]
    public BanInputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(string id)
    {
        var student = await _userManager.FindByIdAsync(id);
        if (student is null)
        {
            return NotFound();
        }

        Student = student;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string id)
    {
        var student = await _userManager.FindByIdAsync(id);
        if (student is null)
        {
            return NotFound();
        }
        Student = student;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _reservationService.BanStudentAsync(id, _userManager.GetUserId(User)!, Input.Reason, Input.BannedUntil);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return Page();
        }

        TempData["Success"] = _localizer["Student_Banned"].Value;
        return RedirectToPage("./Index");
    }

    public class BanInputModel
    {
        [Required(ErrorMessage = "RequiredField"), StringLength(500, ErrorMessage = "StringLengthField")]
        [Display(Name = "Reason")]
        public string Reason { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [Display(Name = "BannedUntil")]
        public DateTime? BannedUntil { get; set; }
    }
}
