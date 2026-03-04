using InventoryHold.Contracts.Events;
using InventoryHold.Domain.Services;
using MassTransit;

namespace InventoryHold.Infrastructure.Messaging;

public class HoldEventPublisher : IHoldEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;

    public HoldEventPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public Task PublishHoldCreatedAsync(HoldCreatedEvent evt, CancellationToken cancellationToken = default) =>
        _publishEndpoint.Publish(evt, cancellationToken);

    public Task PublishHoldReleasedAsync(HoldReleasedEvent evt, CancellationToken cancellationToken = default) =>
        _publishEndpoint.Publish(evt, cancellationToken);

    public Task PublishHoldExpiredAsync(HoldExpiredEvent evt, CancellationToken cancellationToken = default) =>
        _publishEndpoint.Publish(evt, cancellationToken);
}
