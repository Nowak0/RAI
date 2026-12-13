using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;

namespace ProjectDefense.Web.Pages.Lecturer;

public class BlockModel : PageModel
{
    private readonly IReservationService _reservationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public BlockModel(IReservationService reservationService, UserManager<ApplicationUser> userManager, IStringLocalizer<SharedResource> localizer)
    {
        _reservationService = reservationService;
        _userManager = userManager;
        _localizer = localizer;
    }

    [BindProperty]
    [Required(ErrorMessage = "RequiredField")]
    [DataType(DataType.DateTime)]
    [Display(Name = "BlockFrom")]
    public DateTime? From { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "RequiredField")]
    [DataType(DataType.DateTime)]
    [Display(Name = "BlockTo")]
    public DateTime? To { get; set; }

    public void OnGet()
    {
        var start = DateTime.Today.AddDays(1).AddHours(8);
        From = start;
        To = start.AddHours(2);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await _reservationService.BlockPeriodAsync(_userManager.GetUserId(User)!, From!.Value, To!.Value);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            return Page();
        }

        TempData["Success"] = _localizer["Period_Blocked"].Value;
        return RedirectToPage("./Reservations/Index", new { Status = "Blocked" });
    }
}
