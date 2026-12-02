import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { PackageSearch } from 'lucide-react'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { EmptyState, ErrorState, Input } from '@locora/ui'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import { MarketplaceProductCard, ProductGridSkeleton } from '../components/MarketplaceProductCard'
import { Breadcrumbs } from '../components/Chrome'
import { useMarketplaceSearch, type VerticalProduct } from '../hooks/useVerticalProducts'

/** Search every product on the platform, regardless of vertical. */
export function SearchPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const query = searchParams.get('q') ?? ''
  const [addingId, setAddingId] = useState<string | null>(null)

  // The URL is the source of truth: typing debounces a replace, so a search stays shareable and
  // back/forward work. No local mirror, so there is nothing to keep in sync.
  const commit = (value: string) => {
    const next = value.trim()
    setSearchParams(next ? { q: next } : {}, { replace: true })
  }

  const results = useMarketplaceSearch(query)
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

  return (
    <div className="space-y-6">
      <Breadcrumbs items={[{ label: 'Home', to: '/' }, { label: 'Search' }]} />

      <div className="space-y-2">
        <h1 className="text-2xl font-semibold tracking-tight">Search</h1>
        <p className="text-sm text-muted-foreground">
          Every product from every store on Locora.
        </p>
      </div>

      <DebouncedSearchInput value={query} onCommit={commit} />

      {query.trim().length === 0 ? (
        <EmptyState
          icon={PackageSearch}
          title="Search the whole marketplace"
          description="Type a product, a dish or an ingredient to see who sells it."
        />
      ) : results.isLoading ? (
        <ProductGridSkeleton />
      ) : results.error ? (
        <ErrorState
          message={errorMessage(results.error)}
          onRetry={() => void results.refetch()}
        />
      ) : results.products.length === 0 ? (
        <EmptyState
          icon={PackageSearch}
          title={`Nothing matches “${query}”`}
          description="Try a different word, or browse a vertical instead."
        />
      ) : (
        <>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {results.totalCount} result{results.totalCount === 1 ? '' : 's'} for “{query}”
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

/**
 * A text field that owns its keystrokes and commits the value on a debounce. Keeping the draft
 * local means the URL only changes when the shopper pauses, and the route stays shareable.
 */
function DebouncedSearchInput({
  value,
  onCommit,
}: {
  value: string
  onCommit: (value: string) => void
}) {
  const [draft, setDraft] = useState(value)

  // Follow the URL when it changes underneath us, such as browser back or a header search.
  const [lastValue, setLastValue] = useState(value)

  if (value !== lastValue) {
    setLastValue(value)
    setDraft(value)
  }

  useEffect(() => {
    if (draft === value) {
      return
    }

    const timer = setTimeout(() => onCommit(draft), 300)
    return () => clearTimeout(timer)
  }, [draft, value, onCommit])

  return (
    <Input
      value={draft}
      onChange={(event) => setDraft(event.target.value)}
      placeholder="Search products, dishes, essentials…"
      aria-label="Search all products"
      autoFocus
      className="h-control-lg text-base"
    />
  )
}
