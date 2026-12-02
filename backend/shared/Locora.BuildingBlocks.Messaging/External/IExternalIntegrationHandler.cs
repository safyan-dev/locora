namespace Locora.BuildingBlocks.Messaging.External;

/// <summary>
/// Seam for third-party adapters. Adapters subscribe to integration events only, never to
/// domain events, and keep provider SDKs and credentials outside the business services.
/// </summary>
public interface IExternalIntegrationHandler<in TEvent>
    where TEvent : Contracts.IIntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken = default);
}
