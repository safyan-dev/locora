using Locora.Delivery.Domain.Entities;

namespace Locora.Delivery.Application.Abstractions;

public interface ICourierRepository
{
    Task<Courier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Courier?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Courier>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Courier>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    void Add(Courier courier);
}
