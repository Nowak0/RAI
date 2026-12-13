using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.Services;

namespace ProjectDefense.Web.Data;

public static class DbSeeder
{
    public const string LecturerRole = "Lecturer";
    public const string StudentRole = "Student";

    public const string LecturerEmail = "lecturer@projectdefense.local";
    public const string Student1Email = "student1@projectdefense.local";
    public const string Student2Email = "student2@projectdefense.local";
    public const string DefaultPassword = "Pass123!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        foreach (var role in new[] { LecturerRole, StudentRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var lecturer = await EnsureUserAsync(userManager, LecturerEmail, "dr inż. Jan Prowadzący", null, LecturerRole);
        await EnsureUserAsync(userManager, Student1Email, "Anna Studentka", "s180001", StudentRole);
        await EnsureUserAsync(userManager, Student2Email, "Piotr Student", "s180002", StudentRole);

        if (!await context.Rooms.AnyAsync())
        {
            context.Rooms.AddRange(
                new Room { Name = "Network Laboratory", RoomNumber = "EA214", WorkstationsCount = 16 },
                new Room { Name = "Programming Laboratory", RoomNumber = "NE214", WorkstationsCount = 16 }
                );
            await context.SaveChangesAsync();
        }

        if (!await context.LecturerAvailabilities.AnyAsync())
        {
            var room = await context.Rooms.OrderBy(r => r.Id).FirstAsync();
            var tomorrow = DateTime.Today.AddDays(1);
            var availability = new LecturerAvailability
            {
                LecturerId = lecturer.Id,
                RoomId = room.Id,
                StartDate = tomorrow,
                EndDate = tomorrow.AddDays(1),
                DailyStartTime = new TimeOnly(8, 0),
                DailyEndTime = new TimeOnly(10, 0),
                SlotDurationMinutes = 15
            };
            availability.Slots = SlotGenerator.GenerateSlots(availability);
            context.LecturerAvailabilities.Add(availability);
            await context.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager, string email,
        string fullName, string? indexNumber, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                StudentIndexNumber = indexNumber
            };
            var result = await userManager.CreateAsync(user, DefaultPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}