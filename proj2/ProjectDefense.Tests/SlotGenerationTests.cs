using FluentAssertions;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;

namespace ProjectDefense.Tests;

public class SlotGenerationTests
{
    [Fact]
    public void GenerateSlots_TwoDaysFrom8To10With15Minutes_Creates16NonOverlappingSlots()
    {
        var availability = new LecturerAvailability
        {
            StartDate = new DateTime(2026, 11, 10),
            EndDate = new DateTime(2026, 11, 11),
            DailyStartTime = new TimeOnly(8, 0),
            DailyEndTime = new TimeOnly(10, 0),
            SlotDurationMinutes = 15
        };

        var slots = SlotGenerator.GenerateSlots(availability);

        slots.Should().HaveCount(16);
        slots.Should().OnlyContain(s => s.EndTime - s.StartTime == TimeSpan.FromMinutes(15));
        slots.Should().OnlyContain(s => s.StudentId == null && !s.IsBlockedByLecturer);
        slots.First().StartTime.Should().Be(new DateTime(2026, 11, 10, 8, 0, 0));
        slots.Last().EndTime.Should().Be(new DateTime(2026, 11, 11, 10, 0, 0));

        var ordered = slots.OrderBy(s => s.StartTime).ToList();
        for (var i = 1; i < ordered.Count; i++)
        {
            ordered[i].StartTime.Should().BeOnOrAfter(ordered[i - 1].EndTime);
        }
    }

    [Fact]
    public void GenerateSlots_DurationNotDividingWindow_SkipsIncompleteLastSlot()
    {
        var availability = new LecturerAvailability
        {
            StartDate = new DateTime(2026, 11, 10),
            EndDate = new DateTime(2026, 11, 10),
            DailyStartTime = new TimeOnly(8, 0),
            DailyEndTime = new TimeOnly(10, 0),
            SlotDurationMinutes = 25
        };

        var slots = SlotGenerator.GenerateSlots(availability);

        slots.Should().HaveCount(4);
        slots.Last().EndTime.Should().Be(new DateTime(2026, 11, 10, 9, 40, 0));
    }
}
