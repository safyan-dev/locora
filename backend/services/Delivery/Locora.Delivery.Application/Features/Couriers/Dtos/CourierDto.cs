using Locora.Delivery.Domain.Entities;

namespace Locora.Delivery.Application.Features.Couriers.Dtos;

public sealed record CourierDto(
    Guid Id,
    Guid UserId,
    string Name,
    string PhoneNumber,
    bool IsAvailable,
    DateTimeOffset CreatedAt)
{
    public static CourierDto FromDomain(Courier courier)
    {
        ArgumentNullException.ThrowIfNull(courier);

        return new CourierDto(
            courier.Id,
            courier.UserId,
            courier.Name,
            courier.PhoneNumber,
            courier.IsAvailable,
            courier.CreatedAt);
    }
}
