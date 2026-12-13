namespace ProjectDefense.Core.DTOs;

public record RoomDto(int Id, string Name, string RoomNumber, int Capacity);

public record AvailableSlotDto(
    int SlotId,
    string RoomName,
    string LecturerName,
    DateTime StartTime,
    DateTime EndTime);

public record BookSlotRequestDto(int SlotId, string StudentEmail);

public record SlotExportDto(
    DateTime StartTime,
    DateTime EndTime,
    string RoomName,
    string LecturerName,
    string? StudentEmail,
    bool IsBlocked);
