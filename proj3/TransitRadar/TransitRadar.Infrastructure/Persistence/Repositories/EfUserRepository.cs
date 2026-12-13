using Microsoft.EntityFrameworkCore;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Infrastructure.Persistence.Repositories;

public sealed class EfUserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public EfUserRepository(AppDbContext db) => _db = db;

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> FindByUserNameAsync(UserName userName, CancellationToken ct = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.UserName == userName, ct);

    public Task<bool> ExistsAsync(UserName userName, CancellationToken ct = default) =>
        _db.Users.AnyAsync(u => u.UserName == userName, ct);

    public async Task AddAsync(User user, CancellationToken ct = default)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        if (_db.Entry(user).State == EntityState.Detached)
        {
            _db.Users.Update(user);
        }

        await _db.SaveChangesAsync(ct);
    }
}
