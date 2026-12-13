using Microsoft.EntityFrameworkCore;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;

namespace TransitRadar.Infrastructure.Persistence.Repositories;

public sealed class EfWatchpointRepository : IWatchpointRepository
{
    private readonly AppDbContext _db;

    public EfWatchpointRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Watchpoint>> FindByUserAsync(Guid userId, CancellationToken ct = default) =>
        await _db.Watchpoints
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderBy(w => w.CreatedAt)
            .ToListAsync(ct);

    public Task<Watchpoint?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Watchpoints.FirstOrDefaultAsync(w => w.Id == id, ct);

    public async Task AddAsync(Watchpoint watchpoint, CancellationToken ct = default)
    {
        _db.Watchpoints.Add(watchpoint);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Watchpoint watchpoint, CancellationToken ct = default)
    {
        if (_db.Entry(watchpoint).State == EntityState.Detached)
        {
            _db.Watchpoints.Update(watchpoint);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Watchpoint watchpoint, CancellationToken ct = default)
    {
        _db.Watchpoints.Remove(watchpoint);
        await _db.SaveChangesAsync(ct);
    }
}
