using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Features.Merchants.Queries.GetMerchantById;

public sealed record GetMerchantByIdQuery(Guid Id) : IQuery<MerchantDto>;

public sealed class GetMerchantByIdQueryHandler(IMerchantRepository merchants)
    : IQueryHandler<GetMerchantByIdQuery, MerchantDto>
{
    public async Task<Result<MerchantDto>> HandleAsync(
        GetMerchantByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        MerchantEntity merchant = await merchants.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "Merchant was not found.");

        return MerchantDto.FromDomain(merchant);
    }
}
