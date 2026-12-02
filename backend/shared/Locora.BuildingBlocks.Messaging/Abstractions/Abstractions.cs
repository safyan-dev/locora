using Locora.BuildingBlocks.Contracts;

namespace Locora.BuildingBlocks.Messaging.Abstractions;

public interface IEventBus
{
    Task PublishAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken = default);
}

public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken = default);
}

public interface IEventSerializer
{
    string Serialize(IIntegrationEvent integrationEvent);

    IIntegrationEvent Deserialize(string payload, string eventType);
}
