namespace Locora.Order.Application.Abstractions;

/// <summary>
/// Quotes the delivery fee for an order. Fees are always computed server-side —
/// the client never sends one.
/// </summary>
public interface IDeliveryFeePolicy
{
    decimal GetFee();
}
