using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;

namespace ProjectDefense.Web.Pages.Lecturer.Students;

public class IndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IReservationService _reservationService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public IndexModel(UserManager<ApplicationUser> userManager, IReservationService reservationService, IStringLocalizer<SharedResource> localizer)
    {
        _userManager = userManager;
        _reservationService = reservationService;
        _localizer = localizer;
    }

    public IList<ApplicationUser> Students { get; set; } = new List<ApplicationUser>();

    public async Task OnGetAsync()
    {
        Students = (await _userManager.GetUsersInRoleAsync("Student"))
            .OrderBy(u => u.FullName)
            .ToList();
    }

    public async Task<IActionResult> OnPostUnbanAsync(string id)
    {
        var result = await _reservationService.UnbanStudentAsync(id);
        if (result.IsSuccess)
        {
            TempData["Success"] = _localizer["Student_Unbanned"].Value;
        }
        else
        {
            TempData["Error"] = result.ErrorMessage;
        }
        return RedirectToPage();
    }
}
