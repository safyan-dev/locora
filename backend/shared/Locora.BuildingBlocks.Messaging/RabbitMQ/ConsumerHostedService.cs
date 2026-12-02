using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Locora.BuildingBlocks.Messaging.RabbitMQ;

/// <summary>
/// Hosts a consumer for the lifetime of the application. The consumer is resolved from a
/// dedicated scope because hosted services are singletons and consumers depend on scoped
/// services (DbContext, repositories).
/// </summary>
public abstract class ConsumerHostedService<TConsumer> : BackgroundService
    where TConsumer : RabbitMqConsumerBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger _logger;

    protected ConsumerHostedService(IServiceProvider serviceProvider, ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(loggerFactory);

        _serviceProvider = serviceProvider;
        _logger = loggerFactory.CreateLogger(typeof(TConsumer).FullName!);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
        var consumer = scope.ServiceProvider.GetRequiredService<TConsumer>();

        await consumer.StartAsync(stoppingToken).ConfigureAwait(false);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
        finally
        {
            try
            {
                await consumer.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Consumer {Consumer} failed to shut down cleanly", typeof(TConsumer).Name);
            }

            _logger.LogInformation("Consumer {Consumer} stopped", typeof(TConsumer).Name);
        }
    }
}
