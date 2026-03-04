using InventoryHold.Contracts.Events;
using InventoryHold.Domain.Services;

namespace InventoryHold.Server.Messaging;

internal sealed class NullHoldEventPublisher : IHoldEventPublisher
{
    public Task PublishHoldCreatedAsync(HoldCreatedEvent evt, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task PublishHoldReleasedAsync(HoldReleasedEvent evt, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task PublishHoldExpiredAsync(HoldExpiredEvent evt, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
