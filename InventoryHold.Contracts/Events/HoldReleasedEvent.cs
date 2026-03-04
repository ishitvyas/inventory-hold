namespace InventoryHold.Contracts.Events;

public record HoldReleasedEvent(
    string HoldId,
    string ProductId,
    int Quantity,
    DateTime ReleasedAt,
    string? CustomerId,
    string? OrderId,
    bool WasExpired);
