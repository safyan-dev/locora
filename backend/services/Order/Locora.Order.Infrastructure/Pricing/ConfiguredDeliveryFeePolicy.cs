using Locora.Order.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Locora.Order.Infrastructure.Pricing;

/// <summary>
/// Flat delivery fee taken from configuration (Order:DeliveryFee). The client cannot
/// influence what it is charged.
/// </summary>
public sealed class ConfiguredDeliveryFeePolicy(IConfiguration configuration) : IDeliveryFeePolicy
{
    private const decimal DefaultFee = 2.99m;

    public decimal GetFee() => configuration.GetValue<decimal?>("Order:DeliveryFee") ?? DefaultFee;
}
