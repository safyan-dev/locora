namespace Locora.BuildingBlocks.Messaging.RabbitMQ;

public sealed class RabbitMqOptions
{
    public string ConnectionString { get; set; } = "amqp://guest:guest@localhost:5672";

    public string Exchange { get; set; } = "local-commerce.events";

    public ushort PrefetchCount { get; set; } = 10;

    public int RetryLimit { get; set; } = 5;
}
