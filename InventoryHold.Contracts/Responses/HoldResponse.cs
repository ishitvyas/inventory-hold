using InventoryHold.Contracts.Enums;

namespace InventoryHold.Contracts.Responses;

public record HoldResponse(
    string HoldId,
    string ProductId,
    int Quantity,
    HoldStatus Status,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    DateTime? ReleasedAt,
    string? CustomerId,
    string? OrderId);
