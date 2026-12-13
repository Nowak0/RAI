using TransitRadar.Domain.Entities;

namespace TransitRadar.Domain.Interfaces;

public interface IWatchpointRepository
{
    Task<IReadOnlyList<Watchpoint>> FindByUserAsync(Guid userId, CancellationToken ct = default);
    Task<Watchpoint?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Watchpoint watchpoint, CancellationToken ct = default);
    Task UpdateAsync(Watchpoint watchpoint, CancellationToken ct = default);
    Task DeleteAsync(Watchpoint watchpoint, CancellationToken ct = default);
}
