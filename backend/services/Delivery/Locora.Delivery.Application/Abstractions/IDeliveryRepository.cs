using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;
namespace Locora.Delivery.Application.Abstractions;

public interface IDeliveryRepository
{
    Task<DeliveryEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DeliveryEntity?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<DeliveryEntity?> GetByIdWithHistoryAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DeliveryEntity>> GetByCourierIdAsync(Guid courierId, CancellationToken cancellationToken = default);

    void Add(DeliveryEntity delivery);
}
