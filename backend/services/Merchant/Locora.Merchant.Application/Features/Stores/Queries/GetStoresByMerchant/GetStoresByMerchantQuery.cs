using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Stores.Dtos;
using Locora.Merchant.Domain.Entities;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;

namespace Locora.Merchant.Application.Features.Stores.Queries.GetStoresByMerchant;

public sealed record GetStoresByMerchantQuery(Guid MerchantId) : IQuery<IReadOnlyList<StoreDto>>;

public sealed class GetStoresByMerchantQueryHandler(IMerchantRepository merchants, IStoreRepository stores)
    : IQueryHandler<GetStoresByMerchantQuery, IReadOnlyList<StoreDto>>
{
    public async Task<Result<IReadOnlyList<StoreDto>>> HandleAsync(
        GetStoresByMerchantQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        _ = await merchants.GetByIdAsync(query.MerchantId, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "Merchant was not found.");

        IReadOnlyList<Store> merchantStores =
            await stores.GetByMerchantIdAsync(query.MerchantId, cancellationToken);

        IReadOnlyList<StoreDto> items = [.. merchantStores.Select(StoreDto.FromDomain)];

        return Result.Success(items);
    }
}
