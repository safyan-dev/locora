using Locora.Catalog.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Locora.Catalog.Application.Ownership;

/// <summary>
/// Development implementation: store ownership is declared in configuration under
/// <c>Catalog:StoreOwners</c> as <c>{ "&lt;storeId&gt;": "&lt;ownerUserId&gt;" }</c>.
/// </summary>
public sealed class ConfiguredStoreOwnershipValidator(IConfiguration configuration) : IStoreOwnershipValidator
{
    public Task<bool> IsOwnedByAsync(Guid storeId, string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Task.FromResult(false);
        }

        string? owner = configuration[$"Catalog:StoreOwners:{storeId}"];

        return Task.FromResult(string.Equals(owner, userId, StringComparison.Ordinal));
    }
}
