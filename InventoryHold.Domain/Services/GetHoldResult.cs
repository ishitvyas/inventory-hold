using InventoryHold.Contracts.Responses;

namespace InventoryHold.Domain.Services;

public abstract record GetHoldResult
{
    public sealed record Found(HoldResponse Hold, bool IsExpired) : GetHoldResult;
    public sealed record NotFound(string HoldId) : GetHoldResult;
}
