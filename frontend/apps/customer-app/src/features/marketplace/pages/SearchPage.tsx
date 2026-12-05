import { useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { PackageSearch, Pill, ShoppingBasket, UtensilsCrossed, X } from 'lucide-react'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { EmptyState, ErrorState } from '@locora/ui'
import { routes } from '@/app/router/routes'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import { MarketplaceProductCard, ProductGridSkeleton } from '../components/MarketplaceProductCard'
import { DebouncedSearchInput } from '../components/DebouncedSearchInput'
import { FilterBar } from '../components/FilterBar'
import { Breadcrumbs } from '../components/Chrome'
import { parseFilters, writeFilters } from '../components/filters'
import { useMarketplaceSearch, type VerticalProduct } from '../hooks/useVerticalProducts'

const browseLinks = [
  { to: routes.restaurants, label: 'Restaurants', icon: UtensilsCrossed },
  { to: routes.grocery, label: 'Grocery', icon: ShoppingBasket },
  { to: routes.pharmacy, label: 'Pharmacy', icon: Pill },
]

/** Search every product on the platform, regardless of vertical. */
export function SearchPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const query = searchParams.get('q') ?? ''
  const categoryId = searchParams.get('category') ?? ''
  const categoryLabel = searchParams.get('label')
  const filters = parseFilters(searchParams)
  const [addingId, setAddingId] = useState<string | null>(null)

  // The URL is the source of truth: typing debounces a replace, so a search stays shareable and
  // back/forward work. No local mirror, so there is nothing to keep in sync. Filters ride along
  // in the URL, so they survive a new query and a page reload.
  const commit = (value: string) => {
    const next = value.trim()
    const params = new URLSearchParams(searchParams)

    if (next) {
      params.set('q', next)
    } else {
      params.delete('q')
    }

    setSearchParams(params, { replace: true })
  }

  const setFilters = (next: typeof filters) => {
    const params = new URLSearchParams(searchParams)
    writeFilters(params, next)
    setSearchParams(params, { replace: true })
  }

  const clearCategory = () => {
    const params = new URLSearchParams(searchParams)
    params.delete('category')
    params.delete('label')
    setSearchParams(params, { replace: true })
  }

  const results = useMarketplaceSearch(query, 1, {
    ...(categoryId ? { categoryId } : {}),
    sort: filters.sort,
    availableOnly: filters.availableOnly,
    minPrice: filters.minPrice,
    maxPrice: filters.maxPrice,
  })
  const addToCart = useAddCartItem()

  const add = (product: VerticalProduct) => {
    setAddingId(product.id)

    addToCart.mutate(
      {
        request: { productId: product.id, quantity: 1 },
        product: { storeId: product.storeId, name: product.name, price: product.price },
      },
      {
        onSuccess: () => toast.success(`${product.name} added to cart`),
        onError: (error) => toast.error(errorMessage(error)),
        onSettled: () => setAddingId(null),
      },
    )
  }

  const categoryActive = categoryId.length > 0
  const hasQuery = query.trim().length > 0

  return (
    <div className="space-y-6">
      <Breadcrumbs items={[{ label: 'Home', to: '/' }, { label: 'Search' }]} />

      <div className="space-y-2">
        <h1 className="text-2xl font-semibold tracking-tight">Search</h1>
        <p className="text-sm text-muted-foreground">Every product from every store on Locora.</p>
      </div>

      <DebouncedSearchInput
        value={query}
        onCommit={commit}
        placeholder="Search products, dishes, essentials…"
        ariaLabel="Search all products"
        autoFocus
      />

      {categoryActive ? (
        <button
          type="button"
          onClick={clearCategory}
          className="inline-flex items-center gap-1.5 rounded-pill border border-border bg-muted/60 px-3 py-1.5 text-sm transition-colors hover:border-border-strong hover:bg-muted"
          aria-label={
            categoryLabel ? `Clear category filter ${categoryLabel}` : 'Clear category filter'
          }
        >
          <span className="text-muted-foreground">Category:</span>
          <span className="font-medium">{categoryLabel ?? 'All stores'}</span>
          <X className="size-3.5 text-muted-foreground" aria-hidden />
        </button>
      ) : null}

      <FilterBar value={filters} onChange={setFilters} />

      {!hasQuery && !categoryActive ? (
        <EmptyState
          icon={PackageSearch}
          title="Search the whole marketplace"
          description="Type a product, a dish or an ingredient to see who sells it — or browse a vertical."
        >
          <div className="flex flex-wrap justify-center gap-2">
            {browseLinks.map((entry) => (
              <Link
                key={entry.to}
                to={entry.to}
                className="inline-flex items-center gap-1.5 rounded-pill border border-border bg-muted/60 px-3 py-1.5 text-sm font-medium transition-colors hover:border-border-strong hover:bg-muted"
              >
                <entry.icon className="size-3.5 text-muted-foreground" aria-hidden />
                {entry.label}
              </Link>
            ))}
          </div>
        </EmptyState>
      ) : results.isLoading ? (
        <ProductGridSkeleton />
      ) : results.error ? (
        <ErrorState message={errorMessage(results.error)} onRetry={() => void results.refetch()} />
      ) : results.products.length === 0 ? (
        <EmptyState
          icon={PackageSearch}
          title={`Nothing matches “${query.trim() || categoryLabel || 'these filters'}”`}
          description="Try a different word, a wider price band, or clear the filters."
        />
      ) : (
        <>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {results.totalCount} result{results.totalCount === 1 ? '' : 's'}
            {hasQuery
              ? ` for “${query.trim()}”`
              : categoryActive
                ? ` in ${categoryLabel ?? 'this category'}`
                : ''}
          </p>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5">
            {results.products.map((product) => (
              <MarketplaceProductCard
                key={product.id}
                product={product}
                adding={addingId === product.id}
                onAdd={add}
              />
            ))}
          </div>
        </>
      )}
    </div>
  )
}
