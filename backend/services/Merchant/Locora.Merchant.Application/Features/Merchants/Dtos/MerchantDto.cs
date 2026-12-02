using Locora.Merchant.Domain.Enums;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;

namespace Locora.Merchant.Application.Features.Merchants.Dtos;

public sealed record MerchantDto(
    Guid Id,
    string OwnerId,
    string Name,
    string Description,
    MerchantType MerchantType,
    string Email,
    string PhoneNumber,
    string? ImageUrl,
    MerchantStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static MerchantDto FromDomain(MerchantEntity merchant)
    {
        ArgumentNullException.ThrowIfNull(merchant);

        return new MerchantDto(
            merchant.Id,
            merchant.OwnerId,
            merchant.Name,
            merchant.Description,
            merchant.MerchantType,
            merchant.Email,
            merchant.PhoneNumber,
            merchant.ImageUrl,
            merchant.Status,
            merchant.CreatedAt,
            merchant.UpdatedAt);
    }
}
