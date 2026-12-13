using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.DTOs;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;
using ProjectDefense.Web.Data;

namespace ProjectDefense.Web.Services;

public class ReservationService : IReservationService
{
    public const string StudentRole = "Student";
    public const string LecturerRole = "Lecturer";

    private readonly ApplicationDbContext _context;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public ReservationService(ApplicationDbContext context, IStringLocalizer<SharedResource> localizer)
    {
        _context = context;
        _localizer = localizer;
    }

    public async Task<List<RoomDto>> GetAllRoomsAsync()
    {
        return await _context.Rooms
            .AsNoTracking()
            .OrderBy(r => r.RoomNumber)
            .Select(r => new RoomDto(r.Id, r.Name, r.RoomNumber, r.WorkstationsCount))
            .ToListAsync();
    }

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int? roomId)
    {
        var now = DateTime.Now;
        var query = _context.ReservationSlots
            .AsNoTracking()
            .Where(s => s.StudentId == null && !s.IsBlockedByLecturer && s.StartTime > now);

        if (roomId.HasValue)
        {
            query = query.Where(s => s.LecturerAvailability!.RoomId == roomId.Value);
        }

        return await query
            .OrderBy(s => s.StartTime)
            .Select(s => new AvailableSlotDto(
                s.Id,
                s.LecturerAvailability!.Room!.RoomNumber + " (" + s.LecturerAvailability.Room.Name + ")",
                s.LecturerAvailability.Lecturer!.FullName,
                s.StartTime,
                s.EndTime))
            .ToListAsync();
    }

    public async Task<OperationResult> CreateAvailabilityAsync(LecturerAvailability availability)
    {
        availability.StartDate = availability.StartDate.Date;
        availability.EndDate = availability.EndDate.Date;

        if (availability.SlotDurationMinutes < 5 || availability.SlotDurationMinutes > 180)
        {
            return Fail("Error_SlotDurationRange");
        }

        if (availability.EndDate.Date < availability.StartDate.Date)
        {
            return Fail("Error_EndDateBeforeStartDate");
        }

        if (availability.DailyEndTime < availability.DailyStartTime.AddMinutes(availability.SlotDurationMinutes)
            || availability.DailyEndTime <= availability.DailyStartTime)
        {
            return Fail("Error_DailyEndTooEarly");
        }

        if (availability.StartDate.Date < DateTime.Today)
        {
            return Fail("Error_AvailabilityInPast");
        }

        var roomExists = await _context.Rooms.AnyAsync(r => r.Id == availability.RoomId);
        if (!roomExists)
        {
            return Fail("Error_RoomNotFound");
        }

        var sameRoomAvailabilities = await _context.LecturerAvailabilities
            .AsNoTracking()
            .Where(a => a.RoomId == availability.RoomId
                        && a.StartDate <= availability.EndDate
                        && a.EndDate >= availability.StartDate)
            .ToListAsync();

        if (sameRoomAvailabilities.Any(existing => SlotGenerator.Overlaps(existing, availability)))
        {
            return Fail("Error_RoomConflict");
        }

        var now = DateTime.Now;
        var slots = SlotGenerator.GenerateSlots(availability)
            .Where(s => s.StartTime > now)
            .ToList();

        if (slots.Count == 0)
        {
            return Fail("Error_NoSlotsGenerated");
        }

        availability.Slots = slots;
        _context.LecturerAvailabilities.Add(availability);
        await _context.SaveChangesAsync();

        return OperationResult.Success();
    }

    public async Task<OperationResult> BookSlotAsync(int slotId, string studentEmail)
    {
        if (string.IsNullOrWhiteSpace(studentEmail))
        {
            return Fail("Error_StudentNotFound");
        }

        var normalizedEmail = studentEmail.Trim().ToUpperInvariant();
        var student = await _context.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);
        if (student is null)
        {
            return Fail("Error_StudentNotFound");
        }

        return await BookSlotForStudentAsync(slotId, student.Id);
    }

    public async Task<OperationResult> BookSlotForStudentAsync(int slotId, string studentId)
    {
        if (!await IsInRoleAsync(studentId, StudentRole))
        {
            return Fail("Error_StudentNotFound");
        }

        if (await IsStudentBannedAsync(studentId))
        {
            return Fail("Error_StudentBanned");
        }

        var slot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        var slotError = ValidateSlotIsBookable(slot);
        if (slotError is not null)
        {
            return slotError;
        }

        var now = DateTime.Now;
        var hasActiveReservation = await _context.ReservationSlots
            .AnyAsync(s => s.StudentId == studentId && s.StartTime > now);
        if (hasActiveReservation)
        {
            return Fail("Error_AlreadyHasReservation");
        }

        slot!.StudentId = studentId;
        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> CancelOwnReservationAsync(int slotId, string studentId)
    {
        var slot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot is null || slot.StudentId != studentId)
        {
            return Fail("Error_SlotNotFound");
        }

        if (slot.StartTime <= DateTime.Now)
        {
            return Fail("Error_SlotInPast");
        }

        slot.StudentId = null;
        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> RescheduleAsync(string studentId, int newSlotId)
    {
        if (await IsStudentBannedAsync(studentId))
        {
            return Fail("Error_StudentBanned");
        }

        var now = DateTime.Now;
        var currentSlot = await _context.ReservationSlots
            .FirstOrDefaultAsync(s => s.StudentId == studentId && s.StartTime > now);
        if (currentSlot is null)
        {
            return Fail("Error_NoActiveReservation");
        }

        var newSlot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == newSlotId);
        var slotError = ValidateSlotIsBookable(newSlot);
        if (slotError is not null)
        {
            return slotError;
        }

        currentSlot.StudentId = null;
        newSlot!.StudentId = studentId;
        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> CancelReservationByLecturerAsync(int slotId)
    {
        var slot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot is null)
        {
            return Fail("Error_SlotNotFound");
        }

        if (slot.StartTime <= DateTime.Now)
        {
            return Fail("Error_SlotInPast");
        }

        if (slot.StudentId is null)
        {
            return Fail("Error_SlotNotReserved");
        }

        slot.StudentId = null;
        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> MoveStudentAsync(int fromSlotId, int toSlotId)
    {
        var fromSlot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == fromSlotId);
        if (fromSlot is null)
        {
            return Fail("Error_SlotNotFound");
        }

        if (fromSlot.StartTime <= DateTime.Now)
        {
            return Fail("Error_SlotInPast");
        }

        if (fromSlot.StudentId is null)
        {
            return Fail("Error_SlotNotReserved");
        }

        var toSlot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == toSlotId);
        var slotError = ValidateSlotIsBookable(toSlot);
        if (slotError is not null)
        {
            return slotError;
        }

        toSlot!.StudentId = fromSlot.StudentId;
        fromSlot.StudentId = null;
        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> BlockPeriodAsync(string lecturerId, DateTime from, DateTime to)
    {
        if (to <= from)
        {
            return Fail("Error_InvalidPeriod");
        }

        var now = DateTime.Now;
        var slots = await _context.ReservationSlots
            .Where(s => s.LecturerAvailability!.LecturerId == lecturerId
                        && s.StartTime < to
                        && s.EndTime > from
                        && s.StartTime > now)
            .ToListAsync();

        if (slots.Count == 0)
        {
            return Fail("Error_NoSlotsInPeriod");
        }

        foreach (var slot in slots)
        {
            slot.IsBlockedByLecturer = true;
            slot.StudentId = null;
        }

        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> UnblockSlotAsync(int slotId)
    {
        var slot = await _context.ReservationSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot is null)
        {
            return Fail("Error_SlotNotFound");
        }

        if (slot.StartTime <= DateTime.Now)
        {
            return Fail("Error_SlotInPast");
        }

        slot.IsBlockedByLecturer = false;
        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> BanStudentAsync(string studentId, string lecturerId, string reason, DateTime? bannedUntil)
    {
        var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == studentId);
        if (student is null || !await IsInRoleAsync(studentId, StudentRole))
        {
            return Fail("Error_StudentNotFound");
        }

        student.IsBanned = true;
        _context.StudentBans.Add(new StudentBan
        {
            StudentId = studentId,
            BannedByLecturerId = lecturerId,
            Reason = reason,
            BannedUntil = bannedUntil,
            CreatedAt = DateTime.Now
        });

        var now = DateTime.Now;
        var futureReservations = await _context.ReservationSlots
            .Where(s => s.StudentId == studentId && s.StartTime > now)
            .ToListAsync();
        foreach (var slot in futureReservations)
        {
            slot.StudentId = null;
        }

        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<OperationResult> UnbanStudentAsync(string studentId)
    {
        var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == studentId);
        if (student is null)
        {
            return Fail("Error_StudentNotFound");
        }

        student.IsBanned = false;
        var now = DateTime.Now;
        var activeBans = await _context.StudentBans
            .Where(b => b.StudentId == studentId && (b.BannedUntil == null || b.BannedUntil > now))
            .ToListAsync();
        foreach (var ban in activeBans)
        {
            ban.BannedUntil = now;
        }

        await _context.SaveChangesAsync();
        return OperationResult.Success();
    }

    public async Task<bool> IsStudentBannedAsync(string studentId)
    {
        var student = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == studentId);
        if (student is null || !student.IsBanned)
        {
            return false;
        }

        var now = DateTime.Now;
        var bans = await _context.StudentBans.AsNoTracking()
            .Where(b => b.StudentId == studentId)
            .ToListAsync();

        return bans.Count == 0 || bans.Any(b => b.BannedUntil == null || b.BannedUntil > now);
    }

    public async Task<List<SlotExportDto>> GetSlotsForExportAsync(int roomId, DateTime from, DateTime to)
    {
        var fromDate = from.Date;
        var toExclusive = to.Date.AddDays(1);

        return await _context.ReservationSlots
            .AsNoTracking()
            .Where(s => s.LecturerAvailability!.RoomId == roomId
                        && s.StartTime >= fromDate
                        && s.StartTime < toExclusive)
            .OrderBy(s => s.StartTime)
            .Select(s => new SlotExportDto(
                s.StartTime,
                s.EndTime,
                s.LecturerAvailability!.Room!.RoomNumber + " (" + s.LecturerAvailability.Room.Name + ")",
                s.LecturerAvailability.Lecturer!.FullName,
                s.Student != null ? s.Student.Email : null,
                s.IsBlockedByLecturer))
            .ToListAsync();
    }

    private OperationResult? ValidateSlotIsBookable(ReservationSlot? slot)
    {
        if (slot is null)
        {
            return Fail("Error_SlotNotFound");
        }

        if (slot.StartTime <= DateTime.Now)
        {
            return Fail("Error_SlotInPast");
        }

        if (slot.IsBlockedByLecturer)
        {
            return Fail("Error_SlotBlocked");
        }

        if (slot.StudentId is not null)
        {
            return Fail("Error_SlotTaken");
        }

        return null;
    }

    private async Task<bool> IsInRoleAsync(string userId, string roleName)
    {
        return await _context.UserRoles
            .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .AnyAsync(x => x.UserId == userId && x.Name == roleName);
    }

    private OperationResult Fail(string resourceKey) => OperationResult.Failure(_localizer[resourceKey]);
}
