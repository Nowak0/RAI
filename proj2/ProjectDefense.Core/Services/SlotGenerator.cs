using ProjectDefense.Core.Entities;

namespace ProjectDefense.Core.Services;

public static class SlotGenerator
{
    public static List<ReservationSlot> GenerateSlots(LecturerAvailability availability)
    {
        var generatedSlots = new List<ReservationSlot>();

        for (var date = availability.StartDate.Date; date <= availability.EndDate.Date; date = date.AddDays(1))
        {
            var currentSlotStart = date.Add(availability.DailyStartTime.ToTimeSpan());
            var dayEnd = date.Add(availability.DailyEndTime.ToTimeSpan());

            while (currentSlotStart.AddMinutes(availability.SlotDurationMinutes) <= dayEnd)
            {
                var currentSlotEnd = currentSlotStart.AddMinutes(availability.SlotDurationMinutes);
                generatedSlots.Add(new ReservationSlot
                {
                    LecturerAvailability = availability,
                    StartTime = currentSlotStart,
                    EndTime = currentSlotEnd,
                    IsBlockedByLecturer = false,
                    StudentId = null
                });
                currentSlotStart = currentSlotEnd;
            }
        }
        return generatedSlots;
    }

    public static bool Overlaps(LecturerAvailability a, LecturerAvailability b)
    {
        var datesOverlap = a.StartDate.Date <= b.EndDate.Date && a.EndDate.Date >= b.StartDate.Date;
        var hoursOverlap = a.DailyStartTime < b.DailyEndTime && a.DailyEndTime > b.DailyStartTime;
        return datesOverlap && hoursOverlap;
    }
}
