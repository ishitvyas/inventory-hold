using InventoryHold.Contracts.Requests;

namespace InventoryHold.Domain.Services;

public interface IHoldService
{
    Task<IReadOnlyList<Contracts.Responses.HoldResponse>> GetAllHoldsAsync(CancellationToken cancellationToken = default);
    Task<CreateHoldResult> CreateHoldAsync(CreateHoldRequest request, CancellationToken cancellationToken = default);
    Task<GetHoldResult> GetHoldAsync(string holdId, CancellationToken cancellationToken = default);
    Task<ReleaseHoldResult> ReleaseHoldAsync(string holdId, CancellationToken cancellationToken = default);
}
