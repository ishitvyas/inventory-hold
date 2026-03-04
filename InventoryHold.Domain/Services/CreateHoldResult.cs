using InventoryHold.Contracts.Responses;

namespace InventoryHold.Domain.Services;

public abstract record CreateHoldResult
{
    public sealed record Success(HoldResponse Hold) : CreateHoldResult;
    public sealed record ProductNotFound(string ProductId) : CreateHoldResult;
    public sealed record InsufficientStock(string ProductId, int Requested, int Available) : CreateHoldResult;
}
