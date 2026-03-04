namespace InventoryHold.Contracts.Events;

public record HoldExpiredEvent(
    string HoldId,
    string ProductId,
    int Quantity,
    DateTime CreatedAt,
    DateTime ExpiredAt,
    string? CustomerId,
    string? OrderId);
