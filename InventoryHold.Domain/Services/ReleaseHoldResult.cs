using InventoryHold.Contracts.Responses;

namespace InventoryHold.Domain.Services;

public abstract record ReleaseHoldResult
{
    public sealed record Success(HoldResponse Hold) : ReleaseHoldResult;
    public sealed record HoldNotFound(string HoldId) : ReleaseHoldResult;
    public sealed record AlreadyReleased(string HoldId) : ReleaseHoldResult;
}
