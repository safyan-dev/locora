using System.Text.Json;
using System.Text.Json.Serialization;
using Locora.BuildingBlocks.Contracts;

namespace Locora.BuildingBlocks.Messaging.Serialization;

public sealed class JsonEventSerializer : Abstractions.IEventSerializer
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly Dictionary<string, Type> _registry = BuildRegistry();

    public string Serialize(IIntegrationEvent integrationEvent)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        return JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), _options);
    }

    public IIntegrationEvent Deserialize(string payload, string eventType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);

        Type type = _registry.TryGetValue(eventType, out Type? resolved)
            ? resolved
            : throw new InvalidOperationException($"No integration event type is registered for '{eventType}'.");

        return (IIntegrationEvent)JsonSerializer.Deserialize(payload, type, _options)!;
    }

    private static Dictionary<string, Type> BuildRegistry()
    {
        Dictionary<string, Type> registry = [];

        foreach (Type type in typeof(IIntegrationEvent).Assembly.GetTypes())
        {
            if (type.IsInterface
                || type.IsAbstract
                || type.IsGenericTypeDefinition
                || !typeof(IIntegrationEvent).IsAssignableFrom(type))
            {
                continue;
            }

            // Instantiate once to read the strongly typed routing key.
            var instance = (IIntegrationEvent)Activator.CreateInstance(type)!;
            registry[instance.EventType] = type;
        }

        return registry;
    }
}
