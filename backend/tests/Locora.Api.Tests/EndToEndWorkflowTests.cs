using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using Locora.BuildingBlocks.Contracts.Order;
using Locora.Catalog.Application.Features.Products.Dtos;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Infrastructure;
using Locora.Order.Application.Features.Orders.Dtos;
using Locora.Order.Infrastructure;
using Locora.SharedKernel.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Testcontainers.RabbitMq;
using Xunit;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Api.Tests;

/// <summary>
/// Full cross-service workflows: the hosts run their real outbox publishers and consumers
/// against a dedicated RabbitMQ broker (the docker-compose stack, when running, competes
/// for the shared queues), and every step is verified in the receiving service's database.
/// </summary>
public sealed class EndToEndWorkflowTests(E2EBrokerFixture broker) : IClassFixture<E2EBrokerFixture>
{
    private readonly E2EBrokerFixture _broker = broker;

    [Fact]
    public async Task Customer_order_flows_to_the_delivery_service()
    {
        using DeliveryE2EFactory delivery = new(_broker.ConnectionString);
        using OrderE2EFactory orders = new(new ExternalEventRecorder(), _broker.ConnectionString);

        HttpClient customer = orders.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await customer.PostAsJsonAsync("/api/cart/items", new { productId = OrderApiFactory.ProductId, quantity = 2 });
        HttpResponseMessage placed = await customer.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = "9 Elm St",
            customerNotes = (string?)null,
            deliveryFee = 2.99m,
        });

        Assert.Equal(HttpStatusCode.OK, placed.StatusCode);
        OrderDto? order = await placed.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);

        DeliveryEntity row = await WaitForDeliveryAsync(delivery, order.Id);
        Assert.Equal(1, (int)row.Status);
        Assert.Equal($"store:{OrderApiFactory.StoreId}", row.PickupAddress);
        Assert.Equal("9 Elm St", row.DeliveryAddress);

        await delivery.SeedAsync(async context =>
        {
            bool ownership = await context.Set<Delivery.Domain.Entities.OwnedOrder>()
                .AnyAsync(projection => projection.OrderId == order.Id
                    && projection.CustomerId == TestAuth.CustomerUser);
            Assert.True(ownership);
        });
    }

    [Fact]
    public async Task Merchant_confirmation_lifecycle_flows_to_delivery_and_the_external_adapter()
    {
        var recorder = new ExternalEventRecorder();
        using DeliveryE2EFactory delivery = new(_broker.ConnectionString);
        using OrderE2EFactory orders = new(recorder, _broker.ConnectionString);

        HttpClient customer = orders.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await customer.PostAsJsonAsync("/api/cart/items", new { productId = OrderApiFactory.ProductId, quantity = 1 });
        HttpResponseMessage placed = await customer.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = "9 Elm St",
            customerNotes = (string?)null,
            deliveryFee = 2.99m,
        });
        OrderDto? order = await placed.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);

        await WaitForDeliveryAsync(delivery, order.Id);

        HttpClient merchant = orders.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage confirmed = await merchant.PatchAsync($"/api/orders/{order.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        // The confirmed status is correctly persisted.
        OrderDto? persisted = await orders.CreateClient(TestAuth.CustomerUser, Roles.Customer)
            .GetFromJsonAsync<OrderDto>($"/api/orders/{order.Id}");
        Assert.Equal(2, (int)persisted!.Status);

        HttpResponseMessage preparing = await merchant.PatchAsync($"/api/orders/{order.Id}/preparing", null);
        Assert.Equal(HttpStatusCode.OK, preparing.StatusCode);
        HttpResponseMessage ready = await merchant.PatchAsync($"/api/orders/{order.Id}/ready", null);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        OrderDto? readyDto = await ready.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(5, (int)readyDto!.Status);

        // The delivery service flags the delivery ready for pickup when the order is ready.
        await WaitForAsync(async () =>
        {
            bool readyForPickup = false;
            await delivery.SeedAsync(async context =>
            {
                readyForPickup = await context.Deliveries
                    .Where(row => row.OrderId == order.Id)
                    .Select(row => row.IsReadyForPickup)
                    .FirstOrDefaultAsync();
            });
            return readyForPickup;
        }, TimeSpan.FromSeconds(30));

        // The external adapter recorded the confirmation with no third party involved.
        await WaitForAsync(
            () => Task.FromResult(recorder.Messages.Any(message =>
                message.Contains("[external] order confirmed", StringComparison.Ordinal)
                && message.Contains(order.OrderNumber, StringComparison.Ordinal))),
            TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task Delivery_lifecycle_completes_across_services()
    {
        var recorder = new ExternalEventRecorder();
        using DeliveryE2EFactory delivery = new(_broker.ConnectionString);
        using OrderE2EFactory orders = new(recorder, _broker.ConnectionString);

        HttpClient customer = orders.CreateClient(TestAuth.CustomerUser, Roles.Customer);
        await customer.PostAsJsonAsync("/api/cart/items", new { productId = OrderApiFactory.ProductId, quantity = 1 });
        HttpResponseMessage placed = await customer.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = "9 Elm St",
            customerNotes = (string?)null,
            deliveryFee = 2.99m,
        });
        OrderDto? order = await placed.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(order);

        Guid deliveryId = (await WaitForDeliveryAsync(delivery, order.Id)).Id;

        HttpClient courierClient = delivery.CreateClient(TestAuth.CourierUser, Roles.Courier);
        await courierClient.PostAsJsonAsync("/api/couriers", new { name = "E2E Rider", phoneNumber = "+15550909" });
        CourierDto? courier = await courierClient.GetFromJsonAsync<CourierDto>("/api/couriers/me");
        Assert.NotNull(courier);

        HttpClient admin = delivery.CreateClient(TestAuth.AdminUser, Roles.Admin);
        HttpResponseMessage assigned = await admin.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/assign", new { courierId = courier.Id });
        Assert.Equal(HttpStatusCode.OK, assigned.StatusCode);

        await courierClient.PatchAsync($"/api/deliveries/{deliveryId}/pickup", null);
        await courierClient.PatchAsync($"/api/deliveries/{deliveryId}/in-transit", null);
        HttpResponseMessage completed = await courierClient.PatchAsync($"/api/deliveries/{deliveryId}/delivered", null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);

        // The completion event is published by the Delivery service and consumed by the
        // subscribed external adapter in the Order service.
        await WaitForAsync(
            () => Task.FromResult(recorder.Messages.Any(message =>
                message.Contains("[external] delivery completed", StringComparison.Ordinal)
                && message.Contains(deliveryId.ToString(), StringComparison.Ordinal))),
            TimeSpan.FromSeconds(30));

        await delivery.SeedAsync(async context =>
        {
            DeliveryEntity? row = await context.Deliveries.FirstAsync(entity => entity.Id == deliveryId);
            Assert.Equal(5, (int)row.Status);
            Assert.NotNull(row.DeliveredAt);
        });
    }

    [Fact]
    public async Task Product_availability_changes_propagate_to_the_order_service()
    {
        using OrderE2EFactory orders = new(new ExternalEventRecorder(), _broker.ConnectionString);
        using CatalogE2EFactory catalog = new(_broker.ConnectionString);

        Guid storeId = CatalogApiFactory.OwnedStoreId;
        Guid categoryId = await catalog.SeedCategoryAsync(storeId, "E2E Food");
        HttpClient merchant = catalog.CreateClient(TestAuth.MerchantUser, Roles.Merchant);
        HttpResponseMessage created = await merchant.PostAsJsonAsync(
            $"/api/stores/{storeId}/products",
            new { categoryId, name = "E2E Pizza", description = "Fresh from the test", price = 12.50m, imageUrl = (string?)null });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        ProductDto? product = await created.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(product);

        // The product creation is consumed by the order service's catalog projection.
        await WaitForAsync(async () =>
        {
            bool exists = false;
            await orders.SeedAsync(async context =>
            {
                exists = await context.Set<Order.Domain.Entities.CatalogProduct>()
                    .AnyAsync(row => row.ProductId == product.Id);
            });
            return exists;
        }, TimeSpan.FromSeconds(30));

        await orders.SeedAsync(async context =>
        {
            Order.Domain.Entities.CatalogProduct? row =
                await context.Set<Order.Domain.Entities.CatalogProduct>()
                    .FirstOrDefaultAsync(row => row.ProductId == product.Id);
            Assert.NotNull(row);
            Assert.Equal(12.50m, row.Price);
            Assert.True(row.IsAvailable);
        });

        HttpResponseMessage hidden = await merchant.PatchAsJsonAsync(
            $"/api/products/{product.Id}/availability", new { isAvailable = false });
        Assert.Equal(HttpStatusCode.OK, hidden.StatusCode);

        // The availability change reaches the order service's product snapshot.
        await WaitForAsync(async () =>
        {
            bool unavailable = false;
            await orders.SeedAsync(async context =>
            {
                unavailable = !await context.Set<Order.Domain.Entities.CatalogProduct>()
                    .Where(row => row.ProductId == product.Id)
                    .Select(row => row.IsAvailable)
                    .FirstOrDefaultAsync();
            });
            return unavailable;
        }, TimeSpan.FromSeconds(30));
    }

    private static async Task<DeliveryEntity> WaitForDeliveryAsync(DeliveryE2EFactory delivery, Guid orderId)
    {
        Guid deliveryId = Guid.Empty;

        await WaitForAsync(async () =>
        {
            await delivery.SeedAsync(async context =>
            {
                deliveryId = (await context.Deliveries.FirstOrDefaultAsync(row => row.OrderId == orderId))?.Id ?? Guid.Empty;
            });
            return deliveryId != Guid.Empty;
        }, TimeSpan.FromSeconds(30));

        Assert.NotEqual(Guid.Empty, deliveryId);

        await using AsyncServiceScope scope = delivery.Services.CreateAsyncScope();
        DeliveryDbContext context = scope.ServiceProvider.GetRequiredService<DeliveryDbContext>();
        return await context.Deliveries.FirstAsync(row => row.Id == deliveryId);
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;

        while (!await condition())
        {
            if (DateTimeOffset.UtcNow > deadline)
            {
                throw new TimeoutException("The expected end-to-end state was not reached in time.");
            }

            await Task.Delay(250);
        }
    }
}

/// <summary>A dedicated broker so e2e hosts never compete with a running compose stack.</summary>
public sealed class E2EBrokerFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container = new RabbitMqBuilder()
        .WithImage("rabbitmq:4-management-alpine")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

/// <summary>Order host with consumers enabled and a recording external adapter.</summary>
public sealed class OrderE2EFactory(ExternalEventRecorder recorder, string rabbitConnectionString) : OrderApiFactory
{
    protected override bool RunConsumers => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:RabbitMq", rabbitConnectionString);

        // Re-point the external adapter at a recording logger so tests can prove the
        // third-party subscription consumed its events without a real provider.
        builder.ConfigureServices(services =>
        {
            List<ServiceDescriptor> adapters = [.. services.Where(descriptor =>
                descriptor.ImplementationType?.FullName
                == "Locora.Order.Infrastructure.Messaging.LoggingExternalIntegrationAdapter")];

            Type adapterType = adapters.Select(descriptor => descriptor.ImplementationType).First()!;
            foreach (ServiceDescriptor descriptor in adapters)
            {
                services.Remove(descriptor);
            }

            services.Add(new ServiceDescriptor(
                adapterType,
                _ =>
                {
                    // Keep the recording logger untyped: binding it as ILogger would not match
                    // the adapter's ILogger<T> constructor parameter.
                    object recordingLogger = Activator.CreateInstance(
                        typeof(RecordingLogger<>).MakeGenericType(adapterType), recorder)!;

                    ConstructorInfo constructor = adapterType
                        .GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                        .Single();

                    return constructor.Invoke([recordingLogger]);
                },
                ServiceLifetime.Scoped));
        });
    }
}

/// <summary>Catalog host whose outbox publisher targets the isolated e2e broker.</summary>
public sealed class CatalogE2EFactory(string rabbitConnectionString) : CatalogApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:RabbitMq", rabbitConnectionString);
    }
}

/// <summary>Delivery host with consumers enabled.</summary>
public sealed class DeliveryE2EFactory(string rabbitConnectionString) : DeliveryApiFactory
{
    protected override bool RunConsumers => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:RabbitMq", rabbitConnectionString);
    }
}

public sealed class ExternalEventRecorder
{
    public List<string> Messages { get; } = [];
}

/// <summary>Logger that records the external adapter's formatted output for assertions.</summary>
internal sealed class RecordingLogger<T>(ExternalEventRecorder recorder) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        recorder.Messages.Add(formatter(state, exception));
}
