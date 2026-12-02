using Locora.Delivery.Domain.Entities;

namespace Locora.Delivery.Application.Abstractions;

public interface ICourierRepository
{
    Task<Courier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Courier?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(Courier courier);
}
