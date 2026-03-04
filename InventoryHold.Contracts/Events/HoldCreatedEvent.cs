namespace InventoryHold.Contracts.Events;

public record HoldCreatedEvent(
    string HoldId,
    string ProductId,
    int Quantity,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string? CustomerId,
    string? OrderId);
