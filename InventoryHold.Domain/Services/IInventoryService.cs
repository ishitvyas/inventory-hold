using InventoryHold.Contracts.Responses;

namespace InventoryHold.Domain.Services;

public interface IInventoryService
{
    Task<IReadOnlyList<InventoryItemResponse>> GetInventoryAsync(CancellationToken cancellationToken = default);
}
