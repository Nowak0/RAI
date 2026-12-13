using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;

namespace ProjectDefense.Web.Services;

public static class SlotLabelFormatter
{
    public static string Format(ReservationSlot slot, IStringLocalizer localizer)
    {
        var room = slot.LecturerAvailability?.Room;
        var roomPart = room is null ? string.Empty : $"{localizer["Room"]} {room.RoomNumber} ({room.Name}) – ";
        return $"{roomPart}{slot.StartTime:ddd} {slot.StartTime:d}, {localizer["TimeAbbrev"]} {slot.StartTime:HH:mm}–{slot.EndTime:HH:mm}";
    }
}
