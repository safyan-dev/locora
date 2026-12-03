using Locora.Delivery.Domain.Enums;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;
namespace Locora.Delivery.Application.Abstractions;

public interface IDeliveryRepository
{
    Task<DeliveryEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DeliveryEntity?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<DeliveryEntity?> GetByIdWithHistoryAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DeliveryEntity>> GetByCourierIdAsync(Guid courierId, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<DeliveryEntity> Items, int TotalCount)> ListAsync(
        int page,
        int pageSize,
        DeliveryStatus? status,
        CancellationToken cancellationToken = default);

    void Add(DeliveryEntity delivery);
}
