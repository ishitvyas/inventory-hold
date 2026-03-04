namespace InventoryHold.Contracts.Responses;

public record InventoryItemResponse(
    string ProductId,
    string Name,
    int Quantity);
