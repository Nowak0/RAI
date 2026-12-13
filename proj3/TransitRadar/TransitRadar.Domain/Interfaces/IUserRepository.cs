using TransitRadar.Domain.Entities;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> FindByUserNameAsync(UserName userName, CancellationToken ct = default);
    Task<bool> ExistsAsync(UserName userName, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
}
