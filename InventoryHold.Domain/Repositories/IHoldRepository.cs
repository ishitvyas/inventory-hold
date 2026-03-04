using InventoryHold.Domain.Entities;

namespace InventoryHold.Domain.Repositories;

public interface IHoldRepository
{
    Task<Hold?> GetByIdAsync(string holdId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Hold>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Hold> CreateAsync(Hold hold, CancellationToken cancellationToken = default);
    Task<bool> UpdateStatusAsync(string holdId, Contracts.Enums.HoldStatus status, DateTime? releasedAt = null, CancellationToken cancellationToken = default);
}
