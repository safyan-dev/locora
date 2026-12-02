using Locora.Delivery.Domain.Enums;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;

namespace Locora.Delivery.Application.Features.Deliveries.Dtos;

public sealed record DeliveryStatusHistoryDto(Guid Id, DeliveryStatus Status, string? Notes, DateTimeOffset CreatedAt);

public sealed record DeliveryDto(
    Guid Id,
    Guid OrderId,
    Guid? CourierId,
    DeliveryStatus Status,
    string PickupAddress,
    string DeliveryAddress,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<DeliveryStatusHistoryDto> History)
{
    public static DeliveryDto FromDomain(DeliveryEntity delivery, bool includeHistory = true)
    {
        ArgumentNullException.ThrowIfNull(delivery);

        IReadOnlyList<DeliveryStatusHistoryDto> history = includeHistory
            ? delivery.History
                .OrderBy(entry => entry.CreatedAt)
                .Select(entry => new DeliveryStatusHistoryDto(
                    entry.Id,
                    entry.Status,
                    entry.Notes,
                    entry.CreatedAt))
                .ToList()
            : [];

        return new DeliveryDto(
            delivery.Id,
            delivery.OrderId,
            delivery.CourierId,
            delivery.Status,
            delivery.PickupAddress,
            delivery.DeliveryAddress,
            delivery.CreatedAt,
            delivery.UpdatedAt,
            delivery.DeliveredAt,
            history);
    }
}
