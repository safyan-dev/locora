namespace Locora.SharedKernel.Abstractions.Messaging;

public interface IIntegrationEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredOn { get; }

    string EventName { get; }
}
