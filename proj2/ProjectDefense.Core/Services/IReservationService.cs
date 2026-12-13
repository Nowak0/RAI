using ProjectDefense.Core.DTOs;
using ProjectDefense.Core.Entities;

namespace ProjectDefense.Core.Services;

public interface IReservationService
{
    Task<List<RoomDto>> GetAllRoomsAsync();
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int? roomId);

    Task<OperationResult> CreateAvailabilityAsync(LecturerAvailability availability);

    Task<OperationResult> BookSlotAsync(int slotId, string studentEmail);
    Task<OperationResult> BookSlotForStudentAsync(int slotId, string studentId);
    Task<OperationResult> CancelOwnReservationAsync(int slotId, string studentId);
    Task<OperationResult> RescheduleAsync(string studentId, int newSlotId);

    Task<OperationResult> CancelReservationByLecturerAsync(int slotId);
    Task<OperationResult> MoveStudentAsync(int fromSlotId, int toSlotId);
    Task<OperationResult> BlockPeriodAsync(string lecturerId, DateTime from, DateTime to);
    Task<OperationResult> UnblockSlotAsync(int slotId);

    Task<OperationResult> BanStudentAsync(string studentId, string lecturerId, string reason, DateTime? bannedUntil);
    Task<OperationResult> UnbanStudentAsync(string studentId);
    Task<bool> IsStudentBannedAsync(string studentId);

    Task<List<SlotExportDto>> GetSlotsForExportAsync(int roomId, DateTime from, DateTime to);
}
