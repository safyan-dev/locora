using Locora.Merchant.Domain.Entities;

namespace Locora.Merchant.Application.Features.Stores.Dtos;

public sealed record StoreDto(
    Guid Id,
    Guid MerchantId,
    string Name,
    string Address,
    double? Latitude,
    double? Longitude,
    bool IsOpen,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static StoreDto FromDomain(Store store)
    {
        ArgumentNullException.ThrowIfNull(store);

        return new StoreDto(
            store.Id,
            store.MerchantId,
            store.Name,
            store.Address,
            store.Latitude,
            store.Longitude,
            store.IsOpen,
            store.OpeningTime,
            store.ClosingTime,
            store.CreatedAt,
            store.UpdatedAt);
    }
}
