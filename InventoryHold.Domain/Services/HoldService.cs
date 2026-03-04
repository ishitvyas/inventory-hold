using InventoryHold.Contracts.Enums;
using InventoryHold.Contracts.Events;
using InventoryHold.Contracts.Requests;
using InventoryHold.Contracts.Responses;
using InventoryHold.Domain.Entities;
using InventoryHold.Domain.Repositories;

namespace InventoryHold.Domain.Services;

public class HoldService : IHoldService
{
    private readonly IHoldRepository _holdRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IHoldEventPublisher _eventPublisher;
    private const int DefaultExpirationMinutes = 15;

    public HoldService(
        IHoldRepository holdRepository,
        IInventoryRepository inventoryRepository,
        IHoldEventPublisher eventPublisher)
    {
        _holdRepository = holdRepository;
        _inventoryRepository = inventoryRepository;
        _eventPublisher = eventPublisher;
    }

    public async Task<IReadOnlyList<HoldResponse>> GetAllHoldsAsync(CancellationToken cancellationToken = default)
    {
        var holds = await _holdRepository.GetAllAsync(cancellationToken);
        return holds.Select(ToHoldResponse).ToList();
    }

    public async Task<CreateHoldResult> CreateHoldAsync(CreateHoldRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _inventoryRepository.GetByProductIdAsync(request.ProductId, cancellationToken);
        if (product == null)
            return new CreateHoldResult.ProductNotFound(request.ProductId);

        if (product.Quantity < request.Quantity)
            return new CreateHoldResult.InsufficientStock(request.ProductId, request.Quantity, product.Quantity);

        var reserved = await _inventoryRepository.TryReserveAsync(request.ProductId, request.Quantity, cancellationToken);
        if (!reserved)
            return new CreateHoldResult.InsufficientStock(request.ProductId, request.Quantity, product.Quantity);

        var expirationMinutes = request.ExpirationMinutes ?? DefaultExpirationMinutes;
        var createdAt = DateTime.UtcNow;
        var expiresAt = createdAt.AddMinutes(expirationMinutes);

        var hold = new Hold
        {
            HoldId = Guid.NewGuid().ToString("N"),
            ProductId = request.ProductId,
            Quantity = request.Quantity,
            Status = HoldStatus.Active,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
            CustomerId = request.CustomerId,
            OrderId = request.OrderId
        };

        await _holdRepository.CreateAsync(hold, cancellationToken);

        await _eventPublisher.PublishHoldCreatedAsync(
            new HoldCreatedEvent(
                hold.HoldId,
                hold.ProductId,
                hold.Quantity,
                hold.CreatedAt,
                hold.ExpiresAt,
                hold.CustomerId,
                hold.OrderId),
            cancellationToken);

        var response = ToHoldResponse(hold);
        return new CreateHoldResult.Success(response);
    }

    public async Task<GetHoldResult> GetHoldAsync(string holdId, CancellationToken cancellationToken = default)
    {
        var hold = await _holdRepository.GetByIdAsync(holdId, cancellationToken);
        if (hold == null)
            return new GetHoldResult.NotFound(holdId);

        var isExpired = hold.IsExpired;

        return new GetHoldResult.Found(ToHoldResponse(hold), isExpired);
    }

    public async Task<ReleaseHoldResult> ReleaseHoldAsync(string holdId, CancellationToken cancellationToken = default)
    {
        var hold = await _holdRepository.GetByIdAsync(holdId, cancellationToken);
        if (hold == null)
            return new ReleaseHoldResult.HoldNotFound(holdId);

        if (hold.Status == HoldStatus.Released)
            return new ReleaseHoldResult.AlreadyReleased(holdId);

        var wasExpired = hold.IsExpired;
        var releasedAt = DateTime.UtcNow;

        await _inventoryRepository.RestoreAsync(hold.ProductId, hold.Quantity, cancellationToken);
        await _holdRepository.UpdateStatusAsync(holdId, HoldStatus.Released, releasedAt, cancellationToken);

        if (wasExpired)
        {
            await _eventPublisher.PublishHoldExpiredAsync(
                new HoldExpiredEvent(
                    hold.HoldId,
                    hold.ProductId,
                    hold.Quantity,
                    hold.CreatedAt,
                    releasedAt,
                    hold.CustomerId,
                    hold.OrderId),
                cancellationToken);
        }
        else
        {
            await _eventPublisher.PublishHoldReleasedAsync(
                new HoldReleasedEvent(
                    hold.HoldId,
                    hold.ProductId,
                    hold.Quantity,
                    releasedAt,
                    hold.CustomerId,
                    hold.OrderId,
                    false),
                cancellationToken);
        }

        hold.Status = HoldStatus.Released;
        hold.ReleasedAt = releasedAt;
        return new ReleaseHoldResult.Success(ToHoldResponse(hold));
    }

    private static HoldResponse ToHoldResponse(Hold hold) =>
        new(
            hold.HoldId,
            hold.ProductId,
            hold.Quantity,
            hold.Status,
            hold.CreatedAt,
            hold.ExpiresAt,
            hold.ReleasedAt,
            hold.CustomerId,
            hold.OrderId);
}
