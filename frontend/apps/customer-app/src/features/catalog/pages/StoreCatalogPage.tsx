import { Fragment, useEffect, useState } from 'react'
import { Plus, SearchX, ShoppingBag, UtensilsCrossed } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { cn, formatCurrency } from '@locora/utils'
import {
  AvailabilityBadge,
  Button,
  EmptyState,
  ErrorState,
  OpenStatusBadge,
  Pagination,
  Skeleton,
  Thumbnail,
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from '@locora/ui'
import { merchantTypeLabels, type Product } from '@locora/types'
import { useCategories, useProductSearch, useStoreProducts } from '../hooks/useCatalog'
import { useStore } from '@/features/merchants/hooks/useMerchants'
import { useMerchant } from '@/features/merchants/hooks/useMerchants'
import { Breadcrumbs } from '@/features/marketplace/components/Chrome'
import { DebouncedSearchInput } from '@/features/marketplace/components/DebouncedSearchInput'
import { FilterBar } from '@/features/marketplace/components/FilterBar'
import { defaultFilters, type ProductFilters } from '@/features/marketplace/components/filters'
import { useAddCartItem, useCart } from '@/features/orders/hooks/useOrders'
import { rememberMerchant } from '@/lib/recentlyViewed'
import { routes } from '@/app/router/routes'

export function StoreCatalogPage() {
  const { storeId = '' } = useParams()
  const [page, setPage] = useState(1)
  const [activeCategory, setActiveCategoryRaw] = useState('all')
  const [search, setSearch] = useState('')
  const [filters, setFilters] = useState<ProductFilters>({ ...defaultFilters })

  // Reset paging whenever a filter changes.
  const changeCategory = (value: string) => {
    setActiveCategoryRaw(value)
    setPage(1)
  }

  const changeFilters = (next: ProductFilters) => {
    setFilters(next)
    setPage(1)
  }

  const store = useStore(storeId)
  const merchantQuery = useMerchant(store.data?.merchantId ?? '')
  const merchant = merchantQuery.data

  // Feeds the "recently viewed" rails on the marketplace and merchant pages.
  useEffect(() => {
    if (merchant) {
      rememberMerchant(merchant.id)
    }
  }, [merchant])

  const categories = useCategories(storeId)
  const categoryFilter = activeCategory === 'all' ? {} : { categoryId: activeCategory }
  const searching = search.trim().length > 0
  const priceAndSort = {
    ...(filters.sort !== 'default' ? { sort: filters.sort } : {}),
    ...(filters.availableOnly ? { isAvailable: true } : {}),
    ...(filters.minPrice !== null ? { minPrice: filters.minPrice } : {}),
    ...(filters.maxPrice !== null ? { maxPrice: filters.maxPrice } : {}),
  }
  const products = useStoreProducts(storeId, { page, ...categoryFilter, ...priceAndSort })
  const searchResults = useProductSearch(storeId, search.trim(), page, priceAndSort)

  const activeQuery = searching ? searchResults : products

  const addToCart = useAddCartItem()
  const cart = useCart()
  const [addingId, setAddingId] = useState<string | null>(null)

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

  if (store.isLoading) {
    return <StoreSkeleton />
  }

  if (store.error) {
    return <ErrorState message={errorMessage(store.error)} onRetry={() => void store.refetch()} />
  }

  if (!store.data) {
    return null
  }

  const cartHasOtherStore =
    cart.data !== null && cart.data !== undefined && cart.data.storeId !== storeId

  return (
    <div className="space-y-4">
      {/* Store as a seller: branding, status, address, and a way back to its menu. */}
      <section className="overflow-hidden rounded-card border border-border bg-card">
        <Thumbnail
          src={merchant?.imageUrl}
          alt={store.data.name}
          decorative
          className="h-32 w-full sm:h-40"
        />

        <div className="flex flex-col gap-3 p-5 sm:flex-row sm:items-start sm:justify-between">
          <div className="min-w-0 space-y-1">
            <Breadcrumbs
              items={[
                { label: 'Home', to: '/' },
                { label: 'Stores', to: routes.merchants },
                ...(merchant ? [{ label: merchant.name, to: `/merchants/${merchant.id}` }] : []),
                { label: store.data.name },
              ]}
            />

            <h1 className="text-2xl font-semibold tracking-tight">{store.data.name}</h1>
            {merchant ? (
              <p className="text-sm text-muted-foreground">
                {merchant.name} · {merchantTypeLabels[merchant.merchantType]}
              </p>
            ) : null}
            <p className="text-sm text-muted-foreground">{store.data.address}</p>
          </div>

          <div className="flex shrink-0 flex-wrap items-center gap-2">
            <OpenStatusBadge isOpen={store.data.isOpen} />
            <Button size="sm" variant="outline" asChild>
              <Link to={routes.cart}>
                <ShoppingBag className="size-4" />
                Cart
                {cart.data && cart.data.items.length > 0 ? ` (${cart.data.items.length})` : ''}
              </Link>
            </Button>
          </div>
        </div>
      </section>

      {cartHasOtherStore ? (
        <p className="rounded-control border border-warning/40 bg-warning/10 px-4 py-2 text-sm">
          Your cart holds items from another store. A cart can only contain one store&apos;s items —
          clear it before adding these.
        </p>
      ) : null}

      {/* Search, filters, and the category strip share the full content width so the tools align. */}
      <div className="space-y-3">
        <DebouncedSearchInput
          value={search}
          onCommit={(value) => {
            setSearch(value)
            setPage(1)
          }}
          placeholder="Search this store's products…"
          ariaLabel="Search products"
          className="sm:max-w-none"
        />

        <FilterBar value={filters} onChange={changeFilters} />

        {searching ? (
          <p className="text-sm text-muted-foreground" aria-live="polite">
            {activeQuery.data
              ? `${activeQuery.data.totalCount} result${activeQuery.data.totalCount === 1 ? '' : 's'} for “${search.trim()}”`
              : 'Searching…'}
          </p>
        ) : categories.isLoading ? (
          <Skeleton className="h-9 w-72" />
        ) : categories.error ? (
          <ErrorState
            message={errorMessage(categories.error)}
            onRetry={() => void categories.refetch()}
          />
        ) : (
          <Tabs value={activeCategory} onValueChange={changeCategory}>
            <TabsList className="flex h-auto w-full flex-wrap justify-start">
              <TabsTrigger value="all">All</TabsTrigger>
              {(categories.data ?? []).map((category) => (
                <TabsTrigger key={category.id} value={category.id}>
                  {category.name}
                </TabsTrigger>
              ))}
            </TabsList>

            <TabsContent value={activeCategory}>
              <ProductResults
                query={activeQuery}
                searching={searching}
                onRetry={() => void activeQuery.refetch()}
                onPageChange={setPage}
                renderProduct={(product) => (
                  <ProductCard product={product} adding={addingId === product.id} onAdd={add} />
                )}
              />
            </TabsContent>
          </Tabs>
        )}
      </div>
    </div>
  )
}

function ProductResults({
  query,
  searching,
  onRetry,
  onPageChange,
  renderProduct,
}: {
  query: {
    isLoading: boolean
    error: unknown
    data: { items: Product[]; totalPages: number; page: number; totalCount: number } | undefined
  }
  searching: boolean
  onRetry: () => void
  onPageChange: (page: number) => void
  renderProduct: (product: Product) => React.ReactNode
}) {
  if (query.isLoading) {
    return (
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3" aria-hidden>
        {Array.from({ length: 6 }).map((_, index) => (
          <div key={index} className="space-y-2 rounded-control border border-border bg-card p-4">
            <Skeleton className="h-5 w-1/2" />
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-8 w-24" />
          </div>
        ))}
      </div>
    )
  }

  if (query.error) {
    return <ErrorState message={errorMessage(query.error)} onRetry={onRetry} />
  }

  const items = query.data?.items ?? []

  if (items.length === 0) {
    return (
      <EmptyState
        icon={searching ? SearchX : UtensilsCrossed}
        title={searching ? 'Nothing matches your search' : 'No products here'}
        description={
          searching
            ? 'Try a different term.'
            : 'This store has not published products in this category yet.'
        }
      />
    )
  }

  return (
    <>
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {items.map((product) => (
          <Fragment key={product.id}>{renderProduct(product)}</Fragment>
        ))}
      </div>

      {query.data && query.data.totalPages > 1 ? (
        <Pagination
          page={query.data.page}
          totalPages={query.data.totalPages}
          totalCount={query.data.totalCount}
          onPageChange={onPageChange}
        />
      ) : null}
    </>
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
        !product.isAvailable && 'opacity-60',
      )}
    >
      <Link
        to={`/products/${product.id}`}
        className="block focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-ring"
        aria-label={product.name}
      >
        <Thumbnail
          src={product.imageUrl}
          alt={product.name}
          decorative
          className="aspect-[4/3] w-full transition-transform duration-(--duration-base) ease-(--ease-out) group-hover:scale-[1.03]"
        />
      </Link>

      <div className="flex flex-1 flex-col gap-2 p-4">
        <div className="flex items-start justify-between gap-2">
          <Link to={`/products/${product.id}`} className="font-medium hover:text-primary">
            {product.name}
          </Link>
          <AvailabilityBadge isAvailable={product.isAvailable} />
        </div>

        <p className="line-clamp-2 text-sm text-muted-foreground">{product.description}</p>

        <div className="mt-auto flex items-center justify-between gap-2 pt-1">
          <span className="text-sm font-semibold">{formatCurrency(product.price)}</span>
          <Button
            size="sm"
            disabled={!product.isAvailable}
            isLoading={adding}
            loadingText="Adding"
            onClick={() => onAdd(product)}
          >
            <Plus className="size-4" />
            Add
          </Button>
        </div>
      </div>
    </article>
  )
}

function StoreSkeleton() {
  return (
    <div className="space-y-6" aria-hidden>
      <div className="space-y-2">
        <Skeleton className="h-7 w-56" />
        <Skeleton className="h-4 w-80" />
      </div>
      <Skeleton className="h-9 w-full max-w-sm" />
      <Skeleton className="h-9 w-72" />
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {Array.from({ length: 6 }).map((_, index) => (
          <div key={index} className="space-y-2 rounded-control border border-border bg-card p-4">
            <Skeleton className="h-5 w-1/2" />
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-8 w-24" />
          </div>
        ))}
      </div>
    </div>
  )
}
