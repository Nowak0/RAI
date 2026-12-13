using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using ProjectDefense.Core.Entities;
using ProjectDefense.Web;
using ProjectDefense.Web.Data;
using ProjectDefense.Web.Services;

namespace ProjectDefense.Tests;

public class KeyLocalizer : IStringLocalizer<SharedResource>
{
    public LocalizedString this[string name] => new(name, name);
    public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Enumerable.Empty<LocalizedString>();
}

public class TestData
{
    public required ApplicationDbContext Context { get; init; }
    public required ReservationService Service { get; init; }
    public required ApplicationUser Lecturer { get; init; }
    public required ApplicationUser Student1 { get; init; }
    public required ApplicationUser Student2 { get; init; }
    public required Room Room { get; init; }
}

public static class TestHelpers
{
    public static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    public static TestData CreateSeeded()
    {
        var context = CreateContext();

        var studentRole = new IdentityRole("Student") { NormalizedName = "STUDENT" };
        var lecturerRole = new IdentityRole("Lecturer") { NormalizedName = "LECTURER" };
        context.Roles.AddRange(studentRole, lecturerRole);

        var lecturer = NewUser("lecturer@test.pl", "Dr Test");
        var student1 = NewUser("student1@test.pl", "Student Jeden");
        var student2 = NewUser("student2@test.pl", "Student Dwa");
        context.Users.AddRange(lecturer, student1, student2);

        context.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = lecturer.Id, RoleId = lecturerRole.Id },
            new IdentityUserRole<string> { UserId = student1.Id, RoleId = studentRole.Id },
            new IdentityUserRole<string> { UserId = student2.Id, RoleId = studentRole.Id });

        var room = new Room { Name = "Laboratorium Sieciowe", RoomNumber = "B214", WorkstationsCount = 16 };
        context.Rooms.Add(room);
        context.SaveChanges();

        return new TestData
        {
            Context = context,
            Service = new ReservationService(context, new KeyLocalizer()),
            Lecturer = lecturer,
            Student1 = student1,
            Student2 = student2,
            Room = room
        };
    }

    public static ReservationSlot AddSlot(TestData data, DateTime start, int minutes = 15, string? studentId = null, bool blocked = false)
    {
        var availability = data.Context.LecturerAvailabilities.FirstOrDefault();
        if (availability is null)
        {
            availability = new LecturerAvailability
            {
                LecturerId = data.Lecturer.Id,
                RoomId = data.Room.Id,
                StartDate = DateTime.Today.AddDays(-30),
                EndDate = DateTime.Today.AddDays(30),
                DailyStartTime = new TimeOnly(0, 0),
                DailyEndTime = new TimeOnly(23, 59),
                SlotDurationMinutes = minutes
            };
            data.Context.LecturerAvailabilities.Add(availability);
        }

        var slot = new ReservationSlot
        {
            LecturerAvailability = availability,
            StartTime = start,
            EndTime = start.AddMinutes(minutes),
            StudentId = studentId,
            IsBlockedByLecturer = blocked
        };
        data.Context.ReservationSlots.Add(slot);
        data.Context.SaveChanges();
        return slot;
    }

    private static ApplicationUser NewUser(string email, string fullName) => new()
    {
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        EmailConfirmed = true,
        FullName = fullName
    };
}
