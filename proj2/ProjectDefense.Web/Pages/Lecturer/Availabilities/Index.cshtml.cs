using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProjectDefense.Core.Entities;
using ProjectDefense.Web.Data;

namespace ProjectDefense.Web.Pages.Lecturer.Availabilities;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public IndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public IList<LecturerAvailability> Availabilities { get; set; } = new List<LecturerAvailability>();

    public async Task OnGetAsync()
    {
        Availabilities = await _context.LecturerAvailabilities
            .AsNoTracking()
            .Include(a => a.Room)
            .Include(a => a.Lecturer)
            .Include(a => a.Slots)
            .OrderByDescending(a => a.StartDate)
            .ToListAsync();
    }
}
