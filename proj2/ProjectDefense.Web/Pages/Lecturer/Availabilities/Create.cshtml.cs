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

namespace ProjectDefense.Web.Pages.Lecturer.Availabilities;

public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public CreateModel(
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

    [BindProperty]
    public AvailabilityInputModel Input { get; set; } = new();

    public SelectList RoomOptions { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync()
    {
        var tomorrow = DateTime.Today.AddDays(1);
        Input = new AvailabilityInputModel
        {
            StartDate = tomorrow,
            EndDate = tomorrow,
            DailyStartTime = new TimeOnly(8, 0),
            DailyEndTime = new TimeOnly(10, 0),
            SlotDurationMinutes = 15
        };
        await PopulateRoomsDropDownListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await PopulateRoomsDropDownListAsync(Input.RoomId);
            return Page();
        }

        var availability = new LecturerAvailability
        {
            LecturerId = _userManager.GetUserId(User)!,
            RoomId = Input.RoomId!.Value,
            StartDate = Input.StartDate!.Value,
            EndDate = Input.EndDate!.Value,
            DailyStartTime = Input.DailyStartTime!.Value,
            DailyEndTime = Input.DailyEndTime!.Value,
            SlotDurationMinutes = Input.SlotDurationMinutes
        };

        var result = await _reservationService.CreateAvailabilityAsync(availability);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await PopulateRoomsDropDownListAsync(Input.RoomId);
            return Page();
        }

        TempData["Success"] = string.Format(_localizer["Availability_Created"], availability.Slots.Count);
        return RedirectToPage("./Index");
    }

    private async Task PopulateRoomsDropDownListAsync(object? selectedRoom = null)
    {
        var rooms = await _context.Rooms
            .AsNoTracking()
            .OrderBy(r => r.RoomNumber)
            .Select(r => new { r.Id, Label = r.RoomNumber + " – " + r.Name })
            .ToListAsync();

        RoomOptions = new SelectList(rooms, "Id", "Label", selectedRoom);
    }

    public class AvailabilityInputModel : IValidatableObject
    {
        [Required(ErrorMessage = "RequiredField")]
        [Display(Name = "Room")]
        public int? RoomId { get; set; }

        [Required(ErrorMessage = "RequiredField")]
        [DataType(DataType.Date)]
        [Display(Name = "StartDate")]
        public DateTime? StartDate { get; set; }

        [Required(ErrorMessage = "RequiredField")]
        [DataType(DataType.Date)]
        [Display(Name = "EndDate")]
        public DateTime? EndDate { get; set; }

        [Required(ErrorMessage = "RequiredField")]
        [DataType(DataType.Time)]
        [Display(Name = "DailyStartTime")]
        public TimeOnly? DailyStartTime { get; set; }

        [Required(ErrorMessage = "RequiredField")]
        [DataType(DataType.Time)]
        [Display(Name = "DailyEndTime")]
        public TimeOnly? DailyEndTime { get; set; }

        [Range(5, 180, ErrorMessage = "RangeField")]
        [Display(Name = "SlotDurationMinutes")]
        public int SlotDurationMinutes { get; set; } = 15;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var localizer = validationContext.GetRequiredService<IStringLocalizer<SharedResource>>();

            if (StartDate.HasValue && EndDate.HasValue && EndDate.Value.Date < StartDate.Value.Date)
            {
                yield return new ValidationResult(localizer["Error_EndDateBeforeStartDate"], new[] { nameof(EndDate) });
            }

            if (StartDate.HasValue && StartDate.Value.Date < DateTime.Today)
            {
                yield return new ValidationResult(localizer["Error_AvailabilityInPast"], new[] { nameof(StartDate) });
            }

            if (DailyStartTime.HasValue && DailyEndTime.HasValue
                && (DailyEndTime.Value <= DailyStartTime.Value
                    || DailyEndTime.Value < DailyStartTime.Value.AddMinutes(SlotDurationMinutes)))
            {
                yield return new ValidationResult(localizer["Error_DailyEndTooEarly"], new[] { nameof(DailyEndTime) });
            }
        }
    }
}
