using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.DTOs;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;
using ProjectDefense.Web.Data;
using ProjectDefense.Web.Services;

namespace ProjectDefense.Web.Pages.Student;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public IndexModel(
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

    [BindProperty(SupportsGet = true)]
    public int? RoomId { get; set; }

    public SelectList RoomOptions { get; set; } = default!;

    public List<AvailableSlotDto> AvailableSlots { get; set; } = new();

    public ReservationSlot? MyReservation { get; set; }

    public string? MyReservationLabel { get; set; }

    public bool IsBanned { get; set; }

    public async Task OnGetAsync()
    {
        var studentId = _userManager.GetUserId(User)!;
        IsBanned = await _reservationService.IsStudentBannedAsync(studentId);

        var now = DateTime.Now;
        MyReservation = await _context.ReservationSlots
            .AsNoTracking()
            .Include(s => s.LecturerAvailability!).ThenInclude(a => a.Room)
            .FirstOrDefaultAsync(s => s.StudentId == studentId && s.StartTime > now);
        if (MyReservation is not null)
        {
            MyReservationLabel = SlotLabelFormatter.Format(MyReservation, _localizer);
        }

        var rooms = await _reservationService.GetAllRoomsAsync();
        RoomOptions = new SelectList(rooms.Select(r => new { r.Id, Label = r.RoomNumber + " – " + r.Name }), "Id", "Label", RoomId);

        AvailableSlots = await _reservationService.GetAvailableSlotsAsync(RoomId);
    }

    public async Task<IActionResult> OnPostBookAsync(int id)
    {
        var result = await _reservationService.BookSlotForStudentAsync(id, _userManager.GetUserId(User)!);
        SetStatusMessage(result, "Reservation_Booked");
        return RedirectToPage(new { RoomId });
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var result = await _reservationService.CancelOwnReservationAsync(id, _userManager.GetUserId(User)!);
        SetStatusMessage(result, "Reservation_Cancelled");
        return RedirectToPage(new { RoomId });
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
