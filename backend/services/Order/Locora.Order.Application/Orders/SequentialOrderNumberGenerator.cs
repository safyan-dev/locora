using System.Globalization;
using Locora.Order.Application.Abstractions;
using Locora.SharedKernel.Abstractions.Time;

namespace Locora.Order.Application.Orders;

/// <summary>
/// Produces human-readable order numbers of the form <c>LOC-yyyyMMdd-XXXXXXXX</c>.
/// </summary>
/// <remarks>
/// The suffix is random rather than sequential so numbers are not guessable and do not leak
/// daily order volume. Uniqueness is guaranteed by the unique index on <c>OrderNumber</c>;
/// this type only needs to make collisions vanishingly unlikely.
/// </remarks>
public sealed class SequentialOrderNumberGenerator(IDateTimeProvider timeProvider) : IOrderNumberGenerator
{
    public string Next()
    {
        string date = timeProvider.UtcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        string suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        return $"LOC-{date}-{suffix}";
    }
}
