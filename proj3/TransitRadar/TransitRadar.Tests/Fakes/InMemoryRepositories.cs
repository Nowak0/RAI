using TransitRadar.Domain.Entities;
using TransitRadar.Domain.Interfaces;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Tests.Fakes;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly List<User> _users = new();

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

    public Task<User?> FindByUserNameAsync(UserName userName, CancellationToken ct = default) =>
        Task.FromResult(_users.FirstOrDefault(u => u.UserName == userName));

    public Task<bool> ExistsAsync(UserName userName, CancellationToken ct = default) =>
        Task.FromResult(_users.Any(u => u.UserName == userName));

    public Task AddAsync(User user, CancellationToken ct = default)
    {
        _users.Add(user);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class InMemoryWatchpointRepository : IWatchpointRepository
{
    private readonly List<Watchpoint> _watchpoints = new();

    public Task<IReadOnlyList<Watchpoint>> FindByUserAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Watchpoint>>(_watchpoints.Where(w => w.UserId == userId).ToList());

    public Task<Watchpoint?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_watchpoints.FirstOrDefault(w => w.Id == id));

    public Task AddAsync(Watchpoint watchpoint, CancellationToken ct = default)
    {
        _watchpoints.Add(watchpoint);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Watchpoint watchpoint, CancellationToken ct = default) => Task.CompletedTask;

    public Task DeleteAsync(Watchpoint watchpoint, CancellationToken ct = default)
    {
        _watchpoints.Remove(watchpoint);
        return Task.CompletedTask;
    }
}
