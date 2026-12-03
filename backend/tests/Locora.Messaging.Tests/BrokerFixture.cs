using System.Net;
using System.Net.Sockets;
using Testcontainers.RabbitMq;
using Xunit;

namespace Locora.Messaging.Tests;

/// <summary>
/// One RabbitMQ broker shared by every broker-backed test in this collection. Uses the same
/// image as docker-compose so no pull is needed on machines that already run the stack, and
/// a fixed host port so the endpoint survives the container being restarted.
/// </summary>
[CollectionDefinition(Name)]
public sealed class BrokerCollection : ICollectionFixture<BrokerFixture>
{
    public const string Name = "broker";
}

public sealed class BrokerFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container;

    public BrokerFixture()
    {
        int hostPort = FindFreePort();

        _container = new RabbitMqBuilder()
            .WithImage("rabbitmq:4-management-alpine")
            .WithPortBinding(hostPort, 5672)
            .Build();
    }

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>The endpoint captured at startup, as a long-lived client would have cached.</summary>
    public string InitialConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        InitialConnectionString = _container.GetConnectionString();
    }

    /// <summary>Simulates a broker outage and recovery on the same endpoint.</summary>
    public async Task RestartAsync()
    {
        await _container.StopAsync();
        await _container.StartAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    private static int FindFreePort()
    {
        // Claim a port from the OS, note it, and release it for the container to bind.
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        return port;
    }
}
