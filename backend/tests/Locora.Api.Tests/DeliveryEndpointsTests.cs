using System.Net;
using System.Net.Http.Json;
using Locora.Delivery.Application.Features.Couriers.Dtos;
using Locora.Delivery.Application.Features.Deliveries.Dtos;
using Locora.Delivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;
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
    public async Task Post_deliveries_rejects_non_admin()
    {
        HttpClient client = _factory.CreateClient(TestAuth.MerchantUser, Roles.Merchant);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/deliveries",
            new CreateDeliveryBody(Guid.NewGuid(), "Kitchen", "Customer"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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

    [Fact]
    public async Task Patch_couriers_me_availability_round_trips()
    {
        await _factory.SeedCourierAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage unavailable = await client.PatchAsJsonAsync(
            "/api/couriers/me/availability", new AvailabilityBody(false));
        HttpResponseMessage available = await client.PatchAsJsonAsync(
            "/api/couriers/me/availability", new AvailabilityBody(true));

        Assert.Equal(HttpStatusCode.OK, unavailable.StatusCode);
        Assert.False((await unavailable.Content.ReadFromJsonAsync<CourierDto>())?.IsAvailable);
        Assert.Equal(HttpStatusCode.OK, available.StatusCode);
        Assert.True((await available.Content.ReadFromJsonAsync<CourierDto>())?.IsAvailable);
    }

    [Fact]
    public async Task Put_couriers_me_updates_profile()
    {
        await _factory.SeedCourierAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PutAsJsonAsync(
            "/api/couriers/me", new CourierBody("Renamed Rider", "+15558888"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CourierDto? courier = await response.Content.ReadFromJsonAsync<CourierDto>();
        Assert.Equal("Renamed Rider", courier?.Name);
        Assert.Equal("+15558888", courier?.PhoneNumber);
    }

    [Fact]
    public async Task Post_deliveries_rejects_duplicates_for_the_same_order()
    {
        var orderId = Guid.NewGuid();
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);
        await client.PostAsJsonAsync("/api/deliveries", new CreateDeliveryBody(orderId, "Kitchen", "Customer"));

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/deliveries", new CreateDeliveryBody(orderId, "Kitchen", "Customer"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("delivery.already_exists", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Post_deliveries_assign_rejects_unknown_couriers()
    {
        Guid deliveryId = await _factory.SeedDeliveryAsync();
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/assign", new AssignBody(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_deliveries_assign_rejects_unavailable_couriers()
    {
        // The busy courier is already carrying another delivery, so assignment must refuse.
        Guid busyCourierId = await _factory.SeedBusyCourierAsync();
        Guid freeDeliveryId = await _factory.SeedDeliveryAsync();
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/deliveries/{freeDeliveryId}/assign", new AssignBody(busyCourierId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("courier.unavailable", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Post_deliveries_assign_rejects_non_pending_deliveries()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        Guid otherCourierId = await _factory.SeedCourierAsync(Guid.NewGuid());
        HttpClient client = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            $"/api/deliveries/{deliveryId}/assign", new AssignBody(otherCourierId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("delivery.invalid_transition", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Patch_deliveries_pickup_cannot_repeat()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);
        await client.PatchAsync($"/api/deliveries/{deliveryId}/pickup", null);

        HttpResponseMessage again = await client.PatchAsync($"/api/deliveries/{deliveryId}/pickup", null);

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        ProblemDetails? problem = await again.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("delivery.invalid_transition", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Patch_deliveries_progresses_the_full_lifecycle_and_releases_the_courier()
    {
        HttpClient admin = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);
        var orderId = Guid.NewGuid();

        HttpResponseMessage createdResponse = await admin.PostAsJsonAsync(
            "/api/deliveries", new CreateDeliveryBody(orderId, "Kitchen", "Customer"));
        DeliveryDto? created = await createdResponse.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(1, (int)created!.Status);

        HttpClient courierClient = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);
        CourierDto? courier = await (await courierClient.PostAsJsonAsync(
            "/api/couriers", new CourierBody("Lifecycle Rider", "+15553333")))
            .Content.ReadFromJsonAsync<CourierDto>();

        DeliveryDto? assigned = await (await admin.PostAsJsonAsync(
            $"/api/deliveries/{created.Id}/assign", new AssignBody(courier!.Id)))
            .Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(2, (int)assigned!.Status);

        DeliveryDto? pickedUp = await (await courierClient.PatchAsync(
            $"/api/deliveries/{created.Id}/pickup", null)).Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(3, (int)pickedUp!.Status);

        DeliveryDto? inTransit = await (await courierClient.PatchAsync(
            $"/api/deliveries/{created.Id}/in-transit", null)).Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(4, (int)inTransit!.Status);

        DeliveryDto? delivered = await (await courierClient.PatchAsync(
            $"/api/deliveries/{created.Id}/delivered", null)).Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(5, (int)delivered!.Status);
        Assert.NotNull(delivered.DeliveredAt);

        CourierDto? afterDelivery = await courierClient.GetFromJsonAsync<CourierDto>("/api/couriers/me");
        Assert.True(afterDelivery?.IsAvailable);
    }

    [Fact]
    public async Task Patch_deliveries_failed_records_notes_and_releases_the_courier()
    {
        Guid deliveryId = await _factory.SeedAssignedDeliveryAsync(TestAuth.CourierUser);
        HttpClient client = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);

        HttpResponseMessage response = await client.PatchAsJsonAsync(
            $"/api/deliveries/{deliveryId}/failed", new FailBody("Nobody home"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DeliveryDto? delivery = await response.Content.ReadFromJsonAsync<DeliveryDto>();
        Assert.Equal(6, (int)delivery!.Status);

        CourierDto? courier = await client.GetFromJsonAsync<CourierDto>("/api/couriers/me");
        Assert.True(courier?.IsAvailable);
    }

    [Fact]
    public async Task Get_deliveries_history_records_every_status_change()
    {
        HttpClient admin = _factory.CreateClient(TestAuth.AdminUser, Roles.Admin);
        HttpResponseMessage createdResponse = await admin.PostAsJsonAsync(
            "/api/deliveries", new CreateDeliveryBody(Guid.NewGuid(), "Kitchen", "Customer"));
        DeliveryDto? created = await createdResponse.Content.ReadFromJsonAsync<DeliveryDto>();

        HttpClient courierClient = _factory.CreateClient(TestAuth.CourierUser, Roles.Courier);
        CourierDto? courier = await (await courierClient.PostAsJsonAsync(
            "/api/couriers", new CourierBody("History Rider", "+15554444")))
            .Content.ReadFromJsonAsync<CourierDto>();
        await admin.PostAsJsonAsync($"/api/deliveries/{created!.Id}/assign", new AssignBody(courier!.Id));
        await courierClient.PatchAsync($"/api/deliveries/{created.Id}/pickup", null);
        await courierClient.PatchAsync($"/api/deliveries/{created.Id}/in-transit", null);
        await courierClient.PatchAsync($"/api/deliveries/{created.Id}/delivered", null);

        List<DeliveryStatusHistoryDto>? history = await courierClient.GetFromJsonAsync<List<DeliveryStatusHistoryDto>>(
            $"/api/deliveries/{created.Id}/history");

        Assert.NotNull(history);
        Assert.Equal(5, history.Count);
        for (int index = 0; index < history.Count; index++)
        {
            Assert.Equal(index + 1, (int)history[index].Status);
        }
    }
}

public class DeliveryApiFactory : ApiFactory<Delivery.API.DeliveryApiMarker, DeliveryDbContext>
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

    /** Seeds a courier who is already carrying a delivery, so their id can be used to test refusal. */
    internal async Task<Guid> SeedBusyCourierAsync()
    {
        Guid courierId = Guid.Empty;

        await SeedAsync(context =>
        {
            var courier = CourierEntity.Register(
                Guid.NewGuid(), "Busy Courier", "+15557777", _clock);

            var delivery = DeliveryEntity.Create(Guid.NewGuid(), "Kitchen", "Customer", _clock);
            delivery.Assign(courier, _clock);

            context.Couriers.Add(courier);
            context.Deliveries.Add(delivery);
            courierId = courier.Id;

            return Task.CompletedTask;
        });

        return courierId;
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
