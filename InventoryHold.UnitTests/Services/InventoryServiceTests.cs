using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;
using InventoryHold.Domain.Services;
using Moq;

namespace InventoryHold.UnitTests.Services;

public class InventoryServiceTests
{
    private readonly Mock<IInventoryRepository> _inventoryRepo = new();
    private readonly InventoryService _sut;

    public InventoryServiceTests()
    {
        _sut = new InventoryService(_inventoryRepo.Object);
    }

    [Fact]
    public async Task GetInventory_ReturnsAllItems_MappedCorrectly()
    {
        var items = new List<InventoryItem>
        {
            new() { ProductId = "PROD-001", Name = "Widget A", Quantity = 100 },
            new() { ProductId = "PROD-002", Name = "Widget B", Quantity = 50 }
        };
        _inventoryRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        var result = await _sut.GetInventoryAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal("PROD-001", result[0].ProductId);
        Assert.Equal("Widget A", result[0].Name);
        Assert.Equal(100, result[0].Quantity);
        Assert.Equal("PROD-002", result[1].ProductId);
    }

    [Fact]
    public async Task GetInventory_EmptyRepository_ReturnsEmptyList()
    {
        _inventoryRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<InventoryItem>());

        var result = await _sut.GetInventoryAsync();

        Assert.Empty(result);
    }
}
