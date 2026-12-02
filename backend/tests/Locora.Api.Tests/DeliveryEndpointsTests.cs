using System.Net;
using System.Net.Http.Json;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Infrastructure;
using Xunit;
using CourierEntity = Locora.Delivery.Domain.Entities.Courier;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Api.Tests;

public sealed class DeliveryEndpointsTests : IDisposable
{
    private readonly DeliveryApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private sealed record CourierBody(string Name, string PhoneNumber);

    private sealed record AvailabilityBody(bool IsAvailable);

    private sealed record CreateDeliveryBody(Guid OrderId, string PickupAddress, string DeliveryAddress);

    private sealed record AssignBody(Guid CourierId);

    private sealed record FailBody(string? Notes);

    [Fact]
    public async Task Post_couriers_registers_courier()
    {
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/couriers",
            new CourierBody("Sam Rider", "+15559999"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CourierDto? courier = await response.Content.ReadFromJsonAsync<CourierDto>();
        Assert.Equal(TestAuth.CourierUser, courier?.UserId);
    }

    [Fact]
    public async Task Patch_couriers_me_availability_updates_availability()
    {
        await _factory.SeedCourierAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            "/api/couriers/me/availability",
            new AvailabilityBody(false));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CourierDto? courier = await response.Content.ReadFromJsonAsync<CourierDto>();
        Assert.False(courier?.IsAvailable);
    }

    [Fact]
    public async Task Post_deliveries_creates_delivery()
    {
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/deliveries",
            new CreateDeliveryBody(Guid.NewGuid(), "Kitchen", "Customer"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(1, (int)delivery!.Status);
    }

    [Fact]
    public async Task Get_deliveries_by_id_returns_delivery()
    {
        Guid deliveryId = await _factory.SeedDeliveryAsync();
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        DeliveryDto? delivery = await client.GetFromJsonAsync<DeliveryDto>($"/api/deliveries/{deliveryId}");

        Assert.NotNull(delivery);
        Assert.Equal(deliveryId, delivery.Id);
    }

    [Fact]
    public async Task Get_orders_delivery_returns_delivery_for_order()
    {
        var orderId = Guid.NewGuid();
        Guid deliveryId = await _factory.SeedDeliveryAsync(orderId);
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        DeliveryDto? delivery =
            await client.GetFromJsonAsync<DeliveryDto>($"/api/orders/{orderId}/delivery");

        Assert.NotNull(delivery);
        Assert.Equal(deliveryId, delivery.Id);
    }

    [Fact]
    public async Task Post_deliveries_assign_assigns_courier()
    {
        Guid deliveryId = await _factory.SeedDeliveryAsync();
        Guid courierId = await _factory.SeedCourierAsync(Guid.NewGuid());
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/assign",
            new AssignBody(courierId));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(2, (int)delivery!.Status);
    }

    [Fact]
    public async Task Patch_deliveries_pickup_marks_picked_up()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PatchAsync($"/api/deliveries/{deliveryId}/pickup", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(3, (int)delivery!.Status);
    }

    [Fact]
    public async Task Patch_deliveries_in_transit_marks_in_transit()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser, pickedUp: true);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response =
            await client.PatchAsync($"/api/deliveries/{deliveryId}/in-transit", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(4, (int)delivery!.Status);
    }

    [Fact]
    public async Task Patch_deliveries_delivered_marks_delivered()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser, inTransit: true);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response =
            await client.PatchAsync($"/api/deliveries/{deliveryId}/delivered", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(5, (int)delivery!.Status);
    }

    [Fact]
    public async Task Patch_deliveries_failed_marks_failed()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/deliveries/{deliveryId}/failed",
            new FailBody("Nobody home"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(6, (int)delivery!.Status);
    }

    [Fact]
    public async Task Get_couriers_me_deliveries_lists_assigned_deliveries()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        List<DeliveryDto>? deliveries =
            await client.GetFromJsonAsync<List<DeliveryDto>>("/api/couriers/me/deliveries");

        Assert.NotNull(deliveries);
        Assert.Contains(deliveries, delivery => delivery.Id == deliveryId);
    }

    [Fact]
    public async Task Get_deliveries_history_returns_status_history()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        List<DeliveryStatusHistoryDto>? history = await client.GetFromJsonAsync<List<DeliveryStatusHistoryDto>>(
            $"/api/deliveries/{deliveryId}/history");

        Assert.NotNull(history);
        Assert.Equal(2, history.Count);
    }
}

public sealed class DeliveryApiFactory : ApiFactory<Delivery.API.DeliveryApiMarker, DeliveryDbContext>
{
    private readonly TestClock _clock = new();

    internal async Task<Guid> SeedCourierAsync(Guid userId)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var courier = CourierEntity.Register(
                userId, "Seeded Courier", "+15550000", _clock);

            id = courier.Id;
            context.Couriers.Add(courier);

            return Task.CompletedTask;
        });

        return id;
    }

    internal async Task<Guid> SeedDeliveryAsync(Guid? orderId = null)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var delivery = DeliveryEntity.Create(
                orderId ?? Guid.NewGuid(), "Kitchen", "Customer", _clock);

            id = delivery.Id;
            context.Deliveries.Add(delivery);

            return Task.CompletedTask;
        });

        return id;
    }

    internal async Task<Guid> SeedAssignedDeliveryAsync(
        Guid courierUserId,
        bool pickedUp = false,
        bool inTransit = false)
    {
        Guid id = Guid.Empty;

        await SeedAsync(context =>
        {
            var courier = CourierEntity.Register(
                courierUserId, "Assigned Courier", "+15551111", _clock);

            var delivery = DeliveryEntity.Create(Guid.NewGuid(), "Kitchen", "Customer", _clock);
            delivery.Assign(courier, _clock);

            if (pickedUp || inTransit)
            {
                delivery.MarkPickedUp(_clock);
            }

            if (inTransit)
            {
                delivery.MarkInTransit(_clock);
            }

            id = delivery.Id;
            context.Couriers.Add(courier);
            context.Deliveries.Add(delivery);

            return Task.CompletedTask;
        });

        return id;
    }
}
