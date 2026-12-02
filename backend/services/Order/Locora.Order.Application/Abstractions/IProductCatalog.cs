namespace Locora.Order.Application.Abstractions;

public sealed record ProductSnapshot(
    Guid ProductId,
    Guid StoreId,
    string Name,
    decimal Price,
    bool IsAvailable);

/// <summary>
/// Reads product information needed at cart and checkout time.
/// </summary>
/// <remarks>
/// Product data belongs to the Catalog service. This phase has no cross-service calls, so
/// the development implementation resolves products from configuration. Prices on an order
/// are always taken from here — never from the request body — so a client cannot dictate
/// what it pays. When Catalog integration lands, only this implementation changes.
/// </remarks>
public interface IProductCatalog
{
    Task<ProductSnapshot?> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}
