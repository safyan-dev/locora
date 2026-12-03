using Testcontainers.PostgreSql;
using Xunit;

namespace Locora.Messaging.Tests;

/// <summary>
/// One PostgreSQL instance for tests that need provider-enforced constraints (unique inbox
/// indexes), using the same image as docker-compose so no pull is needed locally.
/// </summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
