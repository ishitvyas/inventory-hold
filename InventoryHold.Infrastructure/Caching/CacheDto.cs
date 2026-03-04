using InventoryHold.Contracts.Enums;
using InventoryHold.Domain.Entities;

namespace InventoryHold.Infrastructure.Caching;

internal sealed class HoldCacheDto
{
    public string HoldId { get; set; } = null!;
    public string ProductId { get; set; } = null!;
    public int Quantity { get; set; }
    public HoldStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public string? CustomerId { get; set; }
    public string? OrderId { get; set; }

    public Hold ToEntity() => new()
    {
        HoldId = HoldId,
        ProductId = ProductId,
        Quantity = Quantity,
        Status = Status,
        CreatedAt = CreatedAt,
        ExpiresAt = ExpiresAt,
        ReleasedAt = ReleasedAt,
        CustomerId = CustomerId,
        OrderId = OrderId
    };

    public static HoldCacheDto FromEntity(Hold h) => new()
    {
        HoldId = h.HoldId,
        ProductId = h.ProductId,
        Quantity = h.Quantity,
        Status = h.Status,
        CreatedAt = h.CreatedAt,
        ExpiresAt = h.ExpiresAt,
        ReleasedAt = h.ReleasedAt,
        CustomerId = h.CustomerId,
        OrderId = h.OrderId
    };
}

internal sealed class InventoryItemCacheDto
{
    public string ProductId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int Quantity { get; set; }

    public InventoryItem ToEntity() => new()
    {
        ProductId = ProductId,
        Name = Name,
        Quantity = Quantity
    };

    public static InventoryItemCacheDto FromEntity(InventoryItem i) => new()
    {
        ProductId = i.ProductId,
        Name = i.Name,
        Quantity = i.Quantity
    };
}
