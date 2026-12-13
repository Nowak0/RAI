using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;
using ProjectDefense.Web.Data;

namespace ProjectDefense.Web.Pages.Lecturer.Reservations;

public enum SlotStatusFilter
{
    All,
    Free,
    Reserved,
    Blocked,
    Past
}

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public IndexModel(ApplicationDbContext context, IReservationService reservationService, IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _reservationService = reservationService;
        _localizer = localizer;
    }

    [BindProperty(SupportsGet = true)]
    public int? RoomId { get; set; }

    [BindProperty(SupportsGet = true)]
    public SlotStatusFilter Status { get; set; } = SlotStatusFilter.All;

    public SelectList RoomOptions { get; set; } = default!;

    public SelectList StatusOptions { get; set; } = default!;

    public IList<ReservationSlot> Slots { get; set; } = new List<ReservationSlot>();

    public DateTime Now { get; } = DateTime.Now;

    public async Task OnGetAsync()
    {
        var rooms = await _context.Rooms
            .AsNoTracking()
            .OrderBy(r => r.RoomNumber)
            .Select(r => new { r.Id, Label = r.RoomNumber + " – " + r.Name })
            .ToListAsync();
        RoomOptions = new SelectList(rooms, "Id", "Label", RoomId);

        StatusOptions = new SelectList(
            Enum.GetValues<SlotStatusFilter>().Select(s => new { Value = s, Text = _localizer["Status_" + s].Value }),
            "Value", "Text", Status);

        var query = _context.ReservationSlots
            .AsNoTracking()
            .Include(s => s.Student)
            .Include(s => s.LecturerAvailability!).ThenInclude(a => a.Room)
            .Include(s => s.LecturerAvailability!).ThenInclude(a => a.Lecturer)
            .AsQueryable();

        if (RoomId.HasValue)
        {
            query = query.Where(s => s.LecturerAvailability!.RoomId == RoomId.Value);
        }

        var now = Now;
        query = Status switch
        {
            SlotStatusFilter.Free => query.Where(s => s.StartTime > now && s.StudentId == null && !s.IsBlockedByLecturer),
            SlotStatusFilter.Reserved => query.Where(s => s.StartTime > now && s.StudentId != null),
            SlotStatusFilter.Blocked => query.Where(s => s.StartTime > now && s.IsBlockedByLecturer),
            SlotStatusFilter.Past => query.Where(s => s.StartTime <= now),
            _ => query
        };

        Slots = await query.OrderBy(s => s.StartTime).ToListAsync();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var result = await _reservationService.CancelReservationByLecturerAsync(id);
        SetStatusMessage(result, "Reservation_Cancelled");
        return RedirectToPage(new { RoomId, Status });
    }

    public async Task<IActionResult> OnPostUnblockAsync(int id)
    {
        var result = await _reservationService.UnblockSlotAsync(id);
        SetStatusMessage(result, "Slot_Unblocked");
        return RedirectToPage(new { RoomId, Status });
    }

    private void SetStatusMessage(OperationResult result, string successKey)
    {
        if (result.IsSuccess)
        {
            TempData["Success"] = _localizer[successKey].Value;
        }
        else
        {
            TempData["Error"] = result.ErrorMessage;
        }
    }
}
