using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using ProjectDefense.Core.Entities;

namespace ProjectDefense.Tests;

public class RoomConflictDetectionTests
{
    private static LecturerAvailability Window(TestData data, int roomId, int dayOffset, int fromHour, int toHour) => new()
    {
        LecturerId = data.Lecturer.Id,
        RoomId = roomId,
        StartDate = DateTime.Today.AddDays(dayOffset),
        EndDate = DateTime.Today.AddDays(dayOffset + 1),
        DailyStartTime = new TimeOnly(fromHour, 0),
        DailyEndTime = new TimeOnly(toHour, 0),
        SlotDurationMinutes = 15
    };

    [Fact]
    public async Task CreateAvailability_OverlappingWindowInSameRoom_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        (await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 8, 10))).IsSuccess.Should().BeTrue();

        var result = await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 9, 11));

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Error_RoomConflict");
        (await data.Context.LecturerAvailabilities.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task CreateAvailability_AdjacentWindowInSameRoom_IsAccepted()
    {
        var data = TestHelpers.CreateSeeded();
        await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 8, 10));

        var result = await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 10, 12));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAvailability_SameHoursInDifferentRoom_IsAccepted()
    {
        var data = TestHelpers.CreateSeeded();
        var otherRoom = new Room { Name = "Lab 2", RoomNumber = "A101", WorkstationsCount = 10 };
        data.Context.Rooms.Add(otherRoom);
        await data.Context.SaveChangesAsync();
        await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 8, 10));

        var result = await data.Service.CreateAvailabilityAsync(Window(data, otherRoom.Id, 5, 8, 10));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAvailability_SameHoursOnDifferentDays_IsAccepted()
    {
        var data = TestHelpers.CreateSeeded();
        await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 8, 10));

        var result = await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 10, 8, 10));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task CreateAvailability_EndDateBeforeStartDate_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var window = Window(data, data.Room.Id, 5, 8, 10);
        window.EndDate = window.StartDate.AddDays(-1);

        var result = await data.Service.CreateAvailabilityAsync(window);

        result.ErrorMessage.Should().Be("Error_EndDateBeforeStartDate");
    }

    [Fact]
    public async Task CreateAvailability_DailyWindowShorterThanSlot_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var window = Window(data, data.Room.Id, 5, 8, 9);
        window.DailyEndTime = new TimeOnly(8, 10);

        var result = await data.Service.CreateAvailabilityAsync(window);

        result.ErrorMessage.Should().Be("Error_DailyEndTooEarly");
    }

    [Fact]
    public async Task CreateAvailability_ValidWindow_PersistsGeneratedSlots()
    {
        var data = TestHelpers.CreateSeeded();

        var result = await data.Service.CreateAvailabilityAsync(Window(data, data.Room.Id, 5, 8, 10));

        result.IsSuccess.Should().BeTrue();
        (await data.Context.ReservationSlots.CountAsync()).Should().Be(16);
    }
}
