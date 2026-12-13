using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProjectDefense.Core.Entities;

namespace ProjectDefense.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) {}
    
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<LecturerAvailability> LecturerAvailabilities => Set<LecturerAvailability>();
    public DbSet<ReservationSlot> ReservationSlots => Set<ReservationSlot>();
    public DbSet<StudentBan> StudentBans => Set<StudentBan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<LecturerAvailability>(e =>
        {
            e.HasOne(a => a.Room)
                .WithMany(r => r.Availabilities)
                .HasForeignKey(a => a.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Lecturer)
                .WithMany()
                .HasForeignKey(a => a.LecturerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReservationSlot>(e =>
        {
            e.HasOne(s => s.LecturerAvailability)
                .WithMany(a => a.Slots)
                .HasForeignKey(s => s.LecturerAvailabilityId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.Student)
                .WithMany()
                .HasForeignKey(s => s.StudentId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(s => s.StartTime);
        });

        modelBuilder.Entity<StudentBan>(e =>
        {
            e.HasOne(b => b.Student)
                .WithMany()
                .HasForeignKey(b => b.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(b => b.BannedByLecturer)
                .WithMany()
                .HasForeignKey(b => b.BannedByLecturerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}