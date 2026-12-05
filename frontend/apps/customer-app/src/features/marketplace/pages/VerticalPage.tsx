import { useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { PackageSearch, ShieldCheck } from 'lucide-react'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { EmptyState, ErrorState, Skeleton } from '@locora/ui'
import { MerchantType, type Merchant } from '@locora/types'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import { useOpenStore, useSellerDirectory } from '../hooks/useSellers'
import { useVerticalProducts, type VerticalProduct } from '../hooks/useVerticalProducts'
import { DebouncedSearchInput } from '../components/DebouncedSearchInput'
import { FilterBar } from '../components/FilterBar'
import { MarketplaceProductCard } from '../components/MarketplaceProductCard'
import { MerchantTile } from '../components/MerchantTile'
import { VerticalHeader } from '../components/Chrome'
import { verticalFor } from '../components/verticalMeta'
import {
  defaultFilters,
  filtersAreDefault,
  parseFilters,
  writeFilters,
} from '../components/filters'

const RAIL_SIZE = 10

/**
 * The one vertical template: product-first browsing with URL-synced filters, a store rail for
 * discovery, and quick-add everywhere. Restaurants, grocery and pharmacy all render this page —
 * three catalogues, one structure.
 */
export function VerticalPage({ vertical }: { vertical: MerchantType }) {
  const meta = verticalFor(vertical)
  const [searchParams, setSearchParams] = useSearchParams()
  const filters = parseFilters(searchParams)
  const query = searchParams.get('q') ?? ''
  const [addingId, setAddingId] = useState<string | null>(null)

  const { products, categories, isLoading, error, refetch } = useVerticalProducts({
    vertical,
    search: query,
    sort: filters.sort,
    categoryId: filters.categoryId,
    availableOnly: filters.availableOnly,
    minPrice: filters.minPrice,
    maxPrice: filters.maxPrice,
  })

  const directory = useSellerDirectory()
  const stores = useMemo(
    () => directory.merchants.filter((merchant) => merchant.merchantType === vertical),
    [directory.merchants, vertical],
  )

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
        onError: (mutationError) => toast.error(errorMessage(mutationError)),
        onSettled: () => setAddingId(null),
      },
    )
  }

  const setFilters = (next: typeof filters) => {
    const params = new URLSearchParams(searchParams)
    writeFilters(params, next)
    setSearchParams(params)
  }

  const commitSearch = (value: string) => {
    const params = new URLSearchParams(searchParams)

    if (value.trim()) {
      params.set('q', value.trim())
    } else {
      params.delete('q')
    }

    setSearchParams(params, { replace: true })
  }

  const filtersActive = !filtersAreDefault(filters) || query.length > 0

  return (
    <div className="space-y-6">
      <VerticalHeader vertical={meta} />

      {vertical === MerchantType.Pharmacy ? (
        <div className="flex items-start gap-3 rounded-card border border-border bg-subtle p-4">
          <ShieldCheck className="mt-0.5 size-4 shrink-0 text-category-pharmacy" aria-hidden />
          <p className="text-sm text-muted-foreground">
            Medicines are supplied by registered pharmacies. Where a pharmacy requires a
            prescription, the store will contact you before dispensing.
          </p>
        </div>
      ) : null}

      <DebouncedSearchInput
        value={query}
        onCommit={commitSearch}
        placeholder={`Search ${meta.title.toLowerCase()}…`}
        ariaLabel={`Search ${meta.title}`}
      />

      <FilterBar value={filters} onChange={setFilters} categories={categories} />

      {isLoading ? (
        <ProductGrid />
      ) : error ? (
        <ErrorState message={errorMessage(error)} onRetry={refetch} />
      ) : products.length === 0 ? (
        <EmptyState
          icon={PackageSearch}
          title={query ? `Nothing matches “${query}”` : 'No products match these filters'}
          description="Try a different word, a wider price band, or clear the filters."
          action={
            filtersActive
              ? { label: 'Clear filters', onClick: () => setFilters(defaultFilters) }
              : undefined
          }
        />
      ) : (
        <>
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {products.length} product{products.length === 1 ? '' : 's'}
            {query ? ` for “${query}”` : ''}
          </p>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5">
            {products.map((product) => (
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

      <StoreRail
        title={`Stores on ${meta.title}`}
        merchants={stores.slice(0, RAIL_SIZE)}
        isLoading={directory.isLoading}
      />
    </div>
  )
}

function ProductGrid() {
  return (
    <div
      className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5"
      aria-hidden
    >
      {Array.from({ length: 10 }).map((_, index) => (
        <div key={index} className="overflow-hidden rounded-card border border-border bg-card">
          <Skeleton className="aspect-[4/3] w-full rounded-none" />
          <div className="space-y-2 p-3">
            <Skeleton className="h-4 w-4/5" />
            <Skeleton className="h-3 w-1/2" />
          </div>
        </div>
      ))}
    </div>
  )
}

function StoreRail({
  title,
  merchants,
  isLoading,
}: {
  title: string
  merchants: Merchant[]
  isLoading: boolean
}) {
  if (isLoading) {
    return (
      <section aria-label={title} className="space-y-4">
        <h2 className="text-lg font-semibold tracking-tight">{title}</h2>
        <div className="rail -mx-1 gap-4 px-1 pb-1" aria-hidden>
          {Array.from({ length: 5 }).map((_, index) => (
            <div
              key={index}
              className="w-[240px] shrink-0 overflow-hidden rounded-card border border-border bg-card sm:w-[248px]"
            >
              <Skeleton className="h-28 w-full rounded-none" />
              <div className="space-y-2 p-3">
                <Skeleton className="h-4 w-3/4" />
                <Skeleton className="h-3 w-1/2" />
              </div>
            </div>
          ))}
        </div>
      </section>
    )
  }

  if (merchants.length === 0) {
    return null
  }

  return (
    <section aria-label={title} className="space-y-4">
      <h2 className="text-lg font-semibold tracking-tight">{title}</h2>
      <div className="rail -mx-1 gap-4 px-1 pb-1">
        {merchants.map((merchant) => (
          <StoreRailTile key={merchant.id} merchant={merchant} />
        ))}
      </div>
    </section>
  )
}

function StoreRailTile({ merchant }: { merchant: Merchant }) {
  const { store } = useOpenStore(merchant.id)

  return <MerchantTile merchant={merchant} storeId={store?.id} />
}
