import { useState } from 'react'
import { PackageSearch, ShieldCheck, SlidersHorizontal } from 'lucide-react'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { cn } from '@locora/utils'
import { EmptyState, ErrorState, SearchInput, Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@locora/ui'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import { MarketplaceProductCard, ProductGridSkeleton } from '../components/MarketplaceProductCard'
import { VerticalHeader } from '../components/Chrome'
import { verticals } from '../components/verticalMeta'
import { useVerticalProducts, type SortOrder, type VerticalProduct } from '../hooks/useVerticalProducts'
import type { MerchantType } from '@locora/types'



/** Product-first vertical: browse and buy without opening a store first. */
export function ProductVerticalPage({ vertical }: { vertical: MerchantType }) {
  const meta = vertical === verticals.pharmacy.type ? verticals.pharmacy : verticals.grocery
  const [search, setSearch] = useState('')
  const [sort, setSort] = useState<SortOrder>('default')
  const [category, setCategory] = useState<string | null>(null)
  const [addingId, setAddingId] = useState<string | null>(null)

  const { products, categories, isLoading, error, refetch } = useVerticalProducts({
    vertical,
    search,
    sort,
    categoryId: category,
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
        onError: (mutationError) => toast.error(errorMessage(mutationError)),
        onSettled: () => setAddingId(null),
      },
    )
  }

  return (
    <div className="space-y-6">
      <VerticalHeader vertical={meta} />

      {vertical === verticals.pharmacy.type ? (
        <div className="flex items-start gap-3 rounded-card border border-border bg-subtle p-4">
          <ShieldCheck className="mt-0.5 size-4 shrink-0 text-category-pharmacy" aria-hidden />
          <p className="text-sm text-muted-foreground">
            Medicines are supplied by registered pharmacies. Where a pharmacy requires a
            prescription, the store will contact you before dispensing.
          </p>
        </div>
      ) : null}

      <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setCategory(null)}
            className={cn(
              'cursor-pointer rounded-pill border px-3 py-1.5 text-sm transition-colors',
              category === null
                ? 'border-primary bg-primary-subtle font-medium text-foreground'
                : 'border-border text-muted-foreground hover:border-border-strong hover:text-foreground',
            )}
          >
            All
          </button>
          {categories.map((entry) => (
            <button
              key={entry.id}
              type="button"
              onClick={() => setCategory(entry.id)}
              className={cn(
                'cursor-pointer rounded-pill border px-3 py-1.5 text-sm transition-colors',
                category === entry.id
                  ? 'border-primary bg-primary-subtle font-medium text-foreground'
                  : 'border-border text-muted-foreground hover:border-border-strong hover:text-foreground',
              )}
            >
              {entry.name}
            </button>
          ))}
        </div>

        <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
          <SearchInput
            value={search}
            onValueChange={setSearch}
            placeholder={`Search ${meta.title.toLowerCase()}…`}
            aria-label={`Search ${meta.title}`}
          />

          <Select value={sort} onValueChange={(value) => setSort(value as SortOrder)}>
            <SelectTrigger className="h-control w-full sm:w-44" aria-label="Sort products">
              <SlidersHorizontal className="size-3.5 text-muted-foreground" aria-hidden />
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="default">Recommended</SelectItem>
              <SelectItem value="price-asc">Price: low to high</SelectItem>
              <SelectItem value="price-desc">Price: high to low</SelectItem>
              <SelectItem value="name">Name A–Z</SelectItem>
            </SelectContent>
          </Select>
        </div>
      </div>

      {isLoading ? (
        <ProductGridSkeleton />
      ) : error ? (
        <ErrorState message={errorMessage(error)} onRetry={refetch} />
      ) : products.length === 0 ? (
        <EmptyState
          icon={PackageSearch}
          title={search ? `Nothing matches “${search}”` : 'No products in this category yet'}
          description="Try a different term, category or vertical."
        />
      ) : (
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
      )}
    </div>
  )
}
