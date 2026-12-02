using Locora.Order.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Locora.Order.Application.Ownership;

internal sealed class ConfiguredStoreOwnershipValidator(IConfiguration configuration) : IStoreOwnershipValidator
{
    public Task<bool> IsOwnedByAsync(Guid storeId, string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Task.FromResult(false);
        }

        string? owner = configuration[$"Order:StoreOwners:{storeId}"];

        return Task.FromResult(string.Equals(owner, userId, StringComparison.Ordinal));
    }
}
