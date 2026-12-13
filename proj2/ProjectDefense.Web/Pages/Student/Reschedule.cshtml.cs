using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;
using ProjectDefense.Web.Data;
using ProjectDefense.Web.Services;

namespace ProjectDefense.Web.Pages.Student;

public class RescheduleModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public RescheduleModel(
        ApplicationDbContext context,
        IReservationService reservationService,
        UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _reservationService = reservationService;
        _userManager = userManager;
        _localizer = localizer;
    }

    public string CurrentSlotLabel { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "RequiredField")]
    [Display(Name = "NewSlot")]
    public int? NewSlotId { get; set; }

    public SelectList SlotOptions { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadAsync())
        {
            TempData["Error"] = _localizer["Error_NoActiveReservation"].Value;
            return RedirectToPage("./Index");
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            var result = await _reservationService.RescheduleAsync(_userManager.GetUserId(User)!, NewSlotId!.Value);
            if (result.IsSuccess)
            {
                TempData["Success"] = _localizer["Reservation_Rescheduled"].Value;
                return RedirectToPage("./Index");
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
        }

        if (!await LoadAsync())
        {
            TempData["Error"] = _localizer["Error_NoActiveReservation"].Value;
            return RedirectToPage("./Index");
        }
        return Page();
    }

    private async Task<bool> LoadAsync()
    {
        var studentId = _userManager.GetUserId(User)!;
        var now = DateTime.Now;

        var current = await _context.ReservationSlots
            .AsNoTracking()
            .Include(s => s.LecturerAvailability!).ThenInclude(a => a.Room)
            .FirstOrDefaultAsync(s => s.StudentId == studentId && s.StartTime > now);
        if (current is null)
        {
            return false;
        }
        CurrentSlotLabel = SlotLabelFormatter.Format(current, _localizer);

        var freeSlots = await _context.ReservationSlots
            .AsNoTracking()
            .Include(s => s.LecturerAvailability!).ThenInclude(a => a.Room)
            .Where(s => s.StudentId == null && !s.IsBlockedByLecturer && s.StartTime > now)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        SlotOptions = new SelectList(
            freeSlots.Select(s => new { s.Id, Label = SlotLabelFormatter.Format(s, _localizer) }),
            "Id", "Label", NewSlotId);
        return true;
    }
}
