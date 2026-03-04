using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Repositories;

namespace InventoryHold.Domain.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;

    public InventoryService(IInventoryRepository inventoryRepository)
    {
        _inventoryRepository = inventoryRepository;
    }

    public async Task<IReadOnlyList<InventoryItemResponse>> GetInventoryAsync(CancellationToken cancellationToken = default)
    {
        var items = await _inventoryRepository.GetAllAsync(cancellationToken);
        return items.Select(i => new InventoryItemResponse(i.ProductId, i.Name, i.Quantity)).ToList();
    }
}
