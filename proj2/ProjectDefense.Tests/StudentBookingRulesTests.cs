using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ProjectDefense.Tests;

public class StudentBookingRulesTests
{
    [Fact]
    public async Task Book_StudentWithActiveReservation_CannotBookSecondSlot()
    {
        var data = TestHelpers.CreateSeeded();
        var first = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));
        var second = TestHelpers.AddSlot(data, DateTime.Now.AddDays(2));

        (await data.Service.BookSlotForStudentAsync(first.Id, data.Student1.Id)).IsSuccess.Should().BeTrue();
        var result = await data.Service.BookSlotForStudentAsync(second.Id, data.Student1.Id);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Be("Error_AlreadyHasReservation");
        (await data.Context.ReservationSlots.FindAsync(second.Id))!.StudentId.Should().BeNull();
    }

    [Fact]
    public async Task BookByEmail_StudentWithActiveReservation_CannotBookSecondSlot()
    {
        var data = TestHelpers.CreateSeeded();
        var first = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));
        var second = TestHelpers.AddSlot(data, DateTime.Now.AddDays(2));

        (await data.Service.BookSlotAsync(first.Id, "student1@test.pl")).IsSuccess.Should().BeTrue();
        var result = await data.Service.BookSlotAsync(second.Id, "STUDENT1@test.pl");

        result.ErrorMessage.Should().Be("Error_AlreadyHasReservation");
    }

    [Fact]
    public async Task Book_PastReservationDoesNotCountAsActive()
    {
        var data = TestHelpers.CreateSeeded();
        TestHelpers.AddSlot(data, DateTime.Now.AddDays(-1), studentId: data.Student1.Id);
        var future = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));

        var result = await data.Service.BookSlotForStudentAsync(future.Id, data.Student1.Id);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Book_PastSlot_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var past = TestHelpers.AddSlot(data, DateTime.Now.AddHours(-2));

        var result = await data.Service.BookSlotForStudentAsync(past.Id, data.Student1.Id);

        result.ErrorMessage.Should().Be("Error_SlotInPast");
    }

    [Fact]
    public async Task Cancel_PastSlot_IsRejectedForStudentAndLecturer()
    {
        var data = TestHelpers.CreateSeeded();
        var past = TestHelpers.AddSlot(data, DateTime.Now.AddHours(-2), studentId: data.Student1.Id);

        (await data.Service.CancelOwnReservationAsync(past.Id, data.Student1.Id)).ErrorMessage.Should().Be("Error_SlotInPast");
        (await data.Service.CancelReservationByLecturerAsync(past.Id)).ErrorMessage.Should().Be("Error_SlotInPast");
        (await data.Service.UnblockSlotAsync(past.Id)).ErrorMessage.Should().Be("Error_SlotInPast");
        (await data.Context.ReservationSlots.FindAsync(past.Id))!.StudentId.Should().Be(data.Student1.Id);
    }

    [Fact]
    public async Task Move_FromPastSlot_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var past = TestHelpers.AddSlot(data, DateTime.Now.AddHours(-2), studentId: data.Student1.Id);
        var future = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));

        var result = await data.Service.MoveStudentAsync(past.Id, future.Id);

        result.ErrorMessage.Should().Be("Error_SlotInPast");
    }

    [Fact]
    public async Task Book_TakenOrBlockedSlot_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var taken = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1), studentId: data.Student2.Id);
        var blocked = TestHelpers.AddSlot(data, DateTime.Now.AddDays(2), blocked: true);

        (await data.Service.BookSlotForStudentAsync(taken.Id, data.Student1.Id)).ErrorMessage.Should().Be("Error_SlotTaken");
        (await data.Service.BookSlotForStudentAsync(blocked.Id, data.Student1.Id)).ErrorMessage.Should().Be("Error_SlotBlocked");
    }

    [Fact]
    public async Task Book_BannedStudent_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var slot = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));
        await data.Service.BanStudentAsync(data.Student1.Id, data.Lecturer.Id, "Nieobecność", null);

        var result = await data.Service.BookSlotForStudentAsync(slot.Id, data.Student1.Id);

        result.ErrorMessage.Should().Be("Error_StudentBanned");
    }

    [Fact]
    public async Task Book_LecturerAccount_IsRejected()
    {
        var data = TestHelpers.CreateSeeded();
        var slot = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));

        var result = await data.Service.BookSlotForStudentAsync(slot.Id, data.Lecturer.Id);

        result.ErrorMessage.Should().Be("Error_StudentNotFound");
    }

    [Fact]
    public async Task Reschedule_MovesReservationToNewSlotAndFreesOldOne()
    {
        var data = TestHelpers.CreateSeeded();
        var current = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1), studentId: data.Student1.Id);
        var target = TestHelpers.AddSlot(data, DateTime.Now.AddDays(2));

        var result = await data.Service.RescheduleAsync(data.Student1.Id, target.Id);

        result.IsSuccess.Should().BeTrue();
        (await data.Context.ReservationSlots.FindAsync(current.Id))!.StudentId.Should().BeNull();
        (await data.Context.ReservationSlots.FindAsync(target.Id))!.StudentId.Should().Be(data.Student1.Id);
    }

    [Fact]
    public async Task Reschedule_ToTakenSlot_KeepsOriginalReservation()
    {
        var data = TestHelpers.CreateSeeded();
        var current = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1), studentId: data.Student1.Id);
        var taken = TestHelpers.AddSlot(data, DateTime.Now.AddDays(2), studentId: data.Student2.Id);

        var result = await data.Service.RescheduleAsync(data.Student1.Id, taken.Id);

        result.ErrorMessage.Should().Be("Error_SlotTaken");
        (await data.Context.ReservationSlots.FindAsync(current.Id))!.StudentId.Should().Be(data.Student1.Id);
    }

    [Fact]
    public async Task Cancel_OwnFutureReservation_FreesSlot()
    {
        var data = TestHelpers.CreateSeeded();
        var slot = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1), studentId: data.Student1.Id);

        var result = await data.Service.CancelOwnReservationAsync(slot.Id, data.Student1.Id);

        result.IsSuccess.Should().BeTrue();
        (await data.Service.GetAvailableSlotsAsync(null)).Should().ContainSingle(s => s.SlotId == slot.Id);
    }

    [Fact]
    public async Task BlockPeriod_BlocksSlotsAndReleasesStudents()
    {
        var data = TestHelpers.CreateSeeded();
        var start = DateTime.Today.AddDays(3).AddHours(8);
        var reserved = TestHelpers.AddSlot(data, start, studentId: data.Student1.Id);
        var free = TestHelpers.AddSlot(data, start.AddMinutes(15));
        var outside = TestHelpers.AddSlot(data, start.AddHours(5));

        var result = await data.Service.BlockPeriodAsync(data.Lecturer.Id, start, start.AddHours(1));

        result.IsSuccess.Should().BeTrue();
        var slots = await data.Context.ReservationSlots.AsNoTracking().ToListAsync();
        slots.Single(s => s.Id == reserved.Id).Should().Match<ProjectDefense.Core.Entities.ReservationSlot>(s => s.IsBlockedByLecturer && s.StudentId == null);
        slots.Single(s => s.Id == free.Id).IsBlockedByLecturer.Should().BeTrue();
        slots.Single(s => s.Id == outside.Id).IsBlockedByLecturer.Should().BeFalse();
    }

    [Fact]
    public async Task GetAvailableSlots_ReturnsOnlyFreeUnblockedFutureSlots()
    {
        var data = TestHelpers.CreateSeeded();
        var ok = TestHelpers.AddSlot(data, DateTime.Now.AddDays(1));
        TestHelpers.AddSlot(data, DateTime.Now.AddDays(1).AddHours(1), studentId: data.Student1.Id);
        TestHelpers.AddSlot(data, DateTime.Now.AddDays(1).AddHours(2), blocked: true);
        TestHelpers.AddSlot(data, DateTime.Now.AddHours(-1));

        var slots = await data.Service.GetAvailableSlotsAsync(null);

        slots.Should().ContainSingle().Which.SlotId.Should().Be(ok.Id);
    }
}
