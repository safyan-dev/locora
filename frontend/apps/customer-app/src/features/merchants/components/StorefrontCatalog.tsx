import { useMemo, useState } from 'react'
import {
  Check,
  ChevronDown,
  Coffee,
  Croissant,
  IceCream,
  Milk,
  PackageSearch,
  Pill,
  Salad,
  Search,
  SlidersHorizontal,
  Soup,
  Store as StoreIcon,
  UtensilsCrossed,
} from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { cn, formatCurrency } from '@locora/utils'
import type { Product } from '@locora/types'
import {
  AvailabilityBadge,
  Button,
  Drawer,
  EmptyState,
  ErrorState,
  Input,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Skeleton,
  Thumbnail,
} from '@locora/ui'
import { useCategories, useStoreProducts } from '@/features/catalog/hooks/useCatalog'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import { CategoryTiles, type CategoryTile } from '@/features/marketplace/components/CategoryTiles'

type Sort = 'default' | 'price-asc' | 'price-desc' | 'name'
type Availability = 'any' | 'available'

/** Maps a store's own category name onto an icon and tint, so the rail reads at a glance. */
function tileFor(name: string): { icon: LucideIcon; tone: string } {
  const key = name.toLowerCase()

  if (/start|soup|appet/.test(key))
    return { icon: Soup, tone: 'bg-category-restaurant/10 text-category-restaurant' }
  if (/salad|veg|produce|fresh/.test(key))
    return { icon: Salad, tone: 'bg-category-grocery/10 text-category-grocery' }
  if (/dessert|sweet|cake/.test(key))
    return { icon: IceCream, tone: 'bg-muted text-foreground' }
  if (/drink|bever|coffee|tea/.test(key)) return { icon: Coffee, tone: 'bg-muted text-foreground' }
  if (/bakery|bread|pastry/.test(key))
    return { icon: Croissant, tone: 'bg-category-restaurant/10 text-category-restaurant' }
  if (/dairy|milk|cheese/.test(key))
    return { icon: Milk, tone: 'bg-category-pharmacy/10 text-category-pharmacy' }
  if (/care|health|wellbeing|everyday|medicine|pharm/.test(key))
    return { icon: Pill, tone: 'bg-category-pharmacy/10 text-category-pharmacy' }
  if (/main|dish|kitchen/.test(key))
    return { icon: UtensilsCrossed, tone: 'bg-category-restaurant/10 text-category-restaurant' }

  return { icon: StoreIcon, tone: 'bg-muted text-muted-foreground' }
}

/**
 * One branch's catalogue: category rail, toolbar, and product grid.
 *
 * Mounted with `key={storeId}`, so switching branch resets the filters with the catalogue rather
 * than syncing state in an effect.
 */
export function StorefrontCatalog({ storeId }: { storeId: string }) {
  const categories = useCategories(storeId)
  const products = useStoreProducts(storeId, { pageSize: 100 })
  const addToCart = useAddCartItem()

  const [category, setCategory] = useState<string | null>(null)
  const [query, setQuery] = useState('')
  const [sort, setSort] = useState<Sort>('default')
  const [availability, setAvailability] = useState<Availability>('any')
  const [filtersOpen, setFiltersOpen] = useState(false)
  const [addingId, setAddingId] = useState<string | null>(null)

  const tiles: CategoryTile[] = useMemo(
    () =>
      (categories.data ?? []).map((entry) => ({
        id: entry.id,
        name: entry.name,
        ...tileFor(entry.name),
      })),
    [categories.data],
  )

  const rows = useMemo(() => {
    const term = query.trim().toLowerCase()

    const list = (products.data?.items ?? []).filter((product) => {
      if (category && product.categoryId !== category) return false
      if (availability === 'available' && !product.isAvailable) return false
      if (term && !product.name.toLowerCase().includes(term)) return false
      return true
    })

    switch (sort) {
      case 'price-asc':
        return [...list].sort((a, b) => a.price - b.price)
      case 'price-desc':
        return [...list].sort((a, b) => b.price - a.price)
      case 'name':
        return [...list].sort((a, b) => a.name.localeCompare(b.name))
      default:
        return list
    }
  }, [products.data?.items, category, availability, query, sort])

  const activeFilters = (availability === 'available' ? 1 : 0) + (category ? 1 : 0)

  const add = (product: Product) => {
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
      <section aria-labelledby="categories-heading" className="space-y-3">
        <h2 id="categories-heading" className="sr-only">
          Categories
        </h2>

        {categories.isLoading ? (
          <div className="rail gap-3" aria-hidden>
            {Array.from({ length: 6 }).map((_, index) => (
              <div key={index} className="w-[104px] shrink-0 space-y-2">
                <Skeleton className="h-[92px] w-full rounded-card" />
                <Skeleton className="h-3 w-3/4" />
              </div>
            ))}
          </div>
        ) : categories.error ? (
          <ErrorState
            message={errorMessage(categories.error)}
            onRetry={() => void categories.refetch()}
          />
        ) : (
          <CategoryTiles categories={tiles} activeId={category} onSelect={setCategory} />
        )}
      </section>

      <section className="space-y-4" aria-labelledby="products-heading">
        <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
          <div className="min-w-0">
            <h2 id="products-heading" className="text-lg font-semibold tracking-tight">
              {category ? (tiles.find((tile) => tile.id === category)?.name ?? 'Products') : 'All products'}
            </h2>
            <p className="text-sm text-muted-foreground" aria-live="polite">
              {rows.length} product{rows.length === 1 ? '' : 's'}
              {category ? ' in this category' : ''}
            </p>
          </div>

          <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
            <div className="relative w-full sm:w-56">
              <Search
                className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
                aria-hidden
              />
              <Input
                value={query}
                onChange={(event) => setQuery(event.target.value)}
                placeholder="Search in this store…"
                aria-label="Search products in this store"
                className="pl-9"
              />
            </div>

            <Button
              variant="outline"
              onClick={() => setFiltersOpen(true)}
              className="justify-between gap-2 sm:justify-center"
            >
              <SlidersHorizontal className="size-4" aria-hidden />
              Filters
              {activeFilters > 0 ? (
                <span className="rounded-pill bg-primary px-1.5 text-2xs font-semibold text-primary-foreground">
                  {activeFilters}
                </span>
              ) : null}
            </Button>

            <Select value={sort} onValueChange={(value) => setSort(value as Sort)}>
              <SelectTrigger className="w-full sm:w-44" aria-label="Sort products">
                <SelectValue />
                <ChevronDown className="size-3.5 text-muted-foreground" aria-hidden />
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

        {products.isLoading ? (
          <ProductGridSkeleton />
        ) : products.error ? (
          <ErrorState
            message={errorMessage(products.error)}
            onRetry={() => void products.refetch()}
          />
        ) : rows.length === 0 ? (
          <EmptyState
            icon={PackageSearch}
            title={query ? `Nothing matches “${query}”` : 'No products here'}
            description="Try another category or clear the filters."
          />
        ) : (
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {rows.map((product) => (
              <ProductCard
                key={product.id}
                product={product}
                adding={addingId === product.id}
                onAdd={add}
              />
            ))}
          </div>
        )}
      </section>

      <Drawer open={filtersOpen} onOpenChange={setFiltersOpen} title="Filters" side="right">
        <div className="space-y-6 p-1">
          <fieldset className="space-y-1.5">
            <legend className="mb-1 text-sm font-medium">Availability</legend>

            {(
              [
                { value: 'any', label: 'All products' },
                { value: 'available', label: 'In stock only' },
              ] as const
            ).map((option) => (
              <label
                key={option.value}
                className="flex cursor-pointer items-center gap-2.5 rounded-control px-2 py-2 text-sm transition-colors hover:bg-muted"
              >
                <input
                  type="radio"
                  name="availability"
                  checked={availability === option.value}
                  onChange={() => setAvailability(option.value)}
                  className="size-4 accent-[var(--color-primary)]"
                />
                {option.label}
              </label>
            ))}
          </fieldset>

          <fieldset className="space-y-1.5">
            <legend className="mb-1 text-sm font-medium">Category</legend>

            <div className="max-h-64 space-y-0.5 overflow-y-auto pr-1">
              <label className="flex cursor-pointer items-center gap-2.5 rounded-control px-2 py-2 text-sm transition-colors hover:bg-muted">
                <input
                  type="radio"
                  name="category"
                  checked={category === null}
                  onChange={() => setCategory(null)}
                  className="size-4 accent-[var(--color-primary)]"
                />
                All categories
              </label>

              {tiles.map((tile) => (
                <label
                  key={tile.id}
                  className="flex cursor-pointer items-center gap-2.5 rounded-control px-2 py-2 text-sm transition-colors hover:bg-muted"
                >
                  <input
                    type="radio"
                    name="category"
                    checked={category === tile.id}
                    onChange={() => setCategory(tile.id)}
                    className="size-4 accent-[var(--color-primary)]"
                  />
                  {tile.name}
                </label>
              ))}
            </div>
          </fieldset>

          <div className="flex gap-2 border-t border-border pt-4">
            <Button
              variant="outline"
              className="flex-1"
              onClick={() => {
                setCategory(null)
                setAvailability('any')
                setQuery('')
              }}
            >
              Clear
            </Button>
            <Button className="flex-1" onClick={() => setFiltersOpen(false)}>
              <Check className="size-4" aria-hidden />
              Show {rows.length}
            </Button>
          </div>
        </div>
      </Drawer>
    </div>
  )
}

function ProductCard({
  product,
  adding,
  onAdd,
}: {
  product: Product
  adding: boolean
  onAdd: (product: Product) => void
}) {
  return (
    <article
      className={cn(
        'group flex flex-col overflow-hidden rounded-card border border-border bg-card transition-colors hover:border-border-strong',
        !product.isAvailable && 'opacity-70',
      )}
    >
      <Link
        to={`/products/${product.id}`}
        aria-label={product.name}
        className="block focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-ring"
      >
        <Thumbnail
          src={product.imageUrl}
          alt={product.name}
          decorative
          className="aspect-[4/3] w-full transition-transform duration-(--duration-base) ease-(--ease-out) group-hover:scale-[1.03]"
        />
      </Link>

      <div className="flex flex-1 flex-col gap-1.5 p-3">
        <div className="flex items-start justify-between gap-2">
          <Link
            to={`/products/${product.id}`}
            className="line-clamp-1 text-sm font-medium transition-colors group-hover:text-primary"
          >
            {product.name}
          </Link>
          {!product.isAvailable ? <AvailabilityBadge isAvailable={false} /> : null}
        </div>

        <p className="line-clamp-1 text-xs text-muted-foreground">{product.description}</p>

        <div className="mt-auto flex items-center justify-between gap-2 pt-1">
          <span className="text-sm font-semibold tabular-nums">{formatCurrency(product.price)}</span>
          <Button
            size="sm"
            variant="outline"
            disabled={!product.isAvailable}
            isLoading={adding}
            loadingText=""
            onClick={() => onAdd(product)}
            aria-label={`Add ${product.name} to cart`}
          >
            Add
          </Button>
        </div>
      </div>
    </article>
  )
}

function ProductGridSkeleton() {
  return (
    <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4" aria-hidden>
      {Array.from({ length: 8 }).map((_, index) => (
        <div key={index} className="overflow-hidden rounded-card border border-border bg-card">
          <Skeleton className="aspect-[4/3] w-full rounded-none" />
          <div className="space-y-2 p-3">
            <Skeleton className="h-4 w-4/5" />
            <Skeleton className="h-3 w-1/2" />
            <Skeleton className="h-4 w-1/3" />
          </div>
        </div>
      ))}
    </div>
  )
}
