using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Locora.BuildingBlocks.Messaging.RabbitMQ;

/// <summary>
/// Hosts a consumer for the lifetime of the application. The consumer is resolved from a
/// dedicated scope because hosted services are singletons and consumers depend on scoped
/// services (DbContext, repositories).
/// </summary>
/// <remarks>
/// The subscription is self-healing: a consumer that cannot start (broker briefly down at
/// boot) or that loses its channel (broker restart, failed automatic recovery) is recycled
/// with a fresh scope after a short delay, so processing resumes on its own.
/// </remarks>
public abstract class ConsumerHostedService<TConsumer> : BackgroundService
    where TConsumer : RabbitMqConsumerBase
{
    private static readonly TimeSpan _reconnectDelay = TimeSpan.FromSeconds(5);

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
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();
                TConsumer consumer = scope.ServiceProvider.GetRequiredService<TConsumer>();

                try
                {
                    await consumer.StartAsync(stoppingToken).ConfigureAwait(false);
                    _logger.LogInformation("Consumer {Consumer} connected", typeof(TConsumer).Name);

                    // Recycle the consumer whenever its channel is no longer open, so a
                    // broker restart or failed automatic recovery leads to a fresh
                    // subscription instead of a silently dead consumer.
                    while (!stoppingToken.IsCancellationRequested)
                    {
                        await Task.Delay(_reconnectDelay, stoppingToken).ConfigureAwait(false);

                        if (!consumer.IsConnected)
                        {
                            _logger.LogWarning(
                                "Consumer {Consumer} lost its connection; reconnecting",
                                typeof(TConsumer).Name);
                            break;
                        }
                    }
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
                        _logger.LogWarning(
                            exception, "Consumer {Consumer} failed to shut down cleanly", typeof(TConsumer).Name);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Shutting down.
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Consumer {Consumer} could not start; retrying in {Delay}s",
                    typeof(TConsumer).Name,
                    _reconnectDelay.TotalSeconds);
            }

            try
            {
                await Task.Delay(_reconnectDelay, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
