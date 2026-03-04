using InventoryHold.Contracts.Enums;

namespace InventoryHold.Domain.Entities;

public class Hold
{
    public required string HoldId { get; init; }
    public required string ProductId { get; init; }
    public required int Quantity { get; init; }
    public HoldStatus Status { get; set; }
    public DateTime CreatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public DateTime? ReleasedAt { get; set; }
    public string? CustomerId { get; init; }
    public string? OrderId { get; init; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt && Status == HoldStatus.Active;
    public bool IsActive => Status == HoldStatus.Active && !IsExpired;
}
