using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;
using ProjectDefense.Web.Data;
using ProjectDefense.Web.Services;

namespace ProjectDefense.Web.Pages.Lecturer.Reservations;

public class MoveModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public MoveModel(ApplicationDbContext context, IReservationService reservationService, IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _reservationService = reservationService;
        _localizer = localizer;
    }

    public ReservationSlot CurrentSlot { get; set; } = default!;

    public string CurrentSlotLabel { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "RequiredField")]
    [Display(Name = "NewSlot")]
    public int? NewSlotId { get; set; }

    public SelectList SlotOptions { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadAsync(id))
        {
            return NotFound();
        }

        if (CurrentSlot.StartTime <= DateTime.Now || CurrentSlot.StudentId is null)
        {
            TempData["Error"] = _localizer["Error_SlotInPast"].Value;
            return RedirectToPage("./Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!ModelState.IsValid)
        {
            if (!await LoadAsync(id))
            {
                return NotFound();
            }
            return Page();
        }

        var result = await _reservationService.MoveStudentAsync(id, NewSlotId!.Value);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            if (!await LoadAsync(id))
            {
                return NotFound();
            }
            return Page();
        }

        TempData["Success"] = _localizer["Reservation_Moved"].Value;
        return RedirectToPage("./Index");
    }

    private async Task<bool> LoadAsync(int id)
    {
        var slot = await _context.ReservationSlots
            .AsNoTracking()
            .Include(s => s.Student)
            .Include(s => s.LecturerAvailability!).ThenInclude(a => a.Room)
            .FirstOrDefaultAsync(s => s.Id == id);
        if (slot is null)
        {
            return false;
        }

        CurrentSlot = slot;
        CurrentSlotLabel = SlotLabelFormatter.Format(slot, _localizer);

        var now = DateTime.Now;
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
