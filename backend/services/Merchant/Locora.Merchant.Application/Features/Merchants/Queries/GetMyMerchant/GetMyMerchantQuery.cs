using Locora.Merchant.Application.Abstractions;
using Locora.Merchant.Application.Features.Merchants.Dtos;
using Locora.SharedKernel.Abstractions.CQRS;
using Locora.SharedKernel.Abstractions.Security;
using Locora.SharedKernel.Exceptions;
using Locora.SharedKernel.Results;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Features.Merchants.Queries.GetMyMerchant;

public sealed record GetMyMerchantQuery : IQuery<MerchantDto>;

public sealed class GetMyMerchantQueryHandler(IMerchantRepository merchants, ICurrentUser currentUser)
    : IQueryHandler<GetMyMerchantQuery, MerchantDto>
{
    public async Task<Result<MerchantDto>> HandleAsync(
        GetMyMerchantQuery query,
        CancellationToken cancellationToken = default)
    {
        string ownerId = currentUser.UserId
            ?? throw new ForbiddenException("An authenticated user is required.");

        MerchantEntity merchant = await merchants.GetByOwnerIdAsync(ownerId, cancellationToken)
            ?? throw new NotFoundException("merchant.not_found", "No merchant profile is linked to this account.");

        return MerchantDto.FromDomain(merchant);
    }
}
