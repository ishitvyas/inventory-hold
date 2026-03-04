namespace InventoryHold.Domain.Entities;

public class InventoryItem
{
    public required string ProductId { get; init; }
    public required string Name { get; init; }
    public int Quantity { get; set; }
}
