using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Merchant.Application.Features.Stores.Queries.GetStoreById;

public sealed record GetStoreByIdQuery(Guid Id) : IQuery<StoreDto>;

public sealed class GetStoreByIdQueryHandler(IStoreRepository stores)
    : IQueryHandler<GetStoreByIdQuery, StoreDto>
{
    public async Task<Result<StoreDto>> HandleAsync(
        GetStoreByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        Store store = await stores.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("store.not_found", "Store was not found.");

        return StoreDto.FromDomain(store);
    }
}
