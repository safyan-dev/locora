import { useState } from 'react'
import { ShoppingBag, UtensilsCrossed } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { useAuth } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { cn, formatCurrency } from '@locora/utils'
import {
  AvailabilityBadge,
  Button,
  EmptyState,
  ErrorState,
  LoadingState,
  OpenStatusBadge,
  PageHeader,
  Pagination,
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
} from '@locora/ui'
import { useCategories, useStoreProducts } from '../hooks/useCatalog'
import { useStore } from '@/features/merchants/hooks/useMerchants'
import { useAddCartItem, useCart } from '@/features/orders/hooks/useOrders'
import { routes } from '@/app/router/routes'

export function StoreCatalogPage() {
  const { storeId = '' } = useParams()
  const [page, setPage] = useState(1)
  const [activeCategory, setActiveCategoryRaw] = useState('all')

  // Reset paging whenever the category filter changes.
  const setActiveCategory = (value: string) => {
    setActiveCategoryRaw(value)
    setPage(1)
  }

  const store = useStore(storeId)
  const categories = useCategories(storeId)
  const categoryFilter = activeCategory === 'all' ? {} : { categoryId: activeCategory }
  const products = useStoreProducts(storeId, { page, ...categoryFilter })

  const { isAuthenticated } = useAuth()
  const addToCart = useAddCartItem()
  const cart = useCart()

  const add = (productId: string, name: string) => {
    if (!isAuthenticated) {
      toast.error('Sign in to add items to your cart.')
      return
    }

    addToCart.mutate(
      { productId, quantity: 1 },
      {
        onSuccess: () => toast.success(`${name} added to cart`),
        onError: (error) => toast.error(errorMessage(error)),
      },
    )
  }

  if (store.isLoading) {
    return <LoadingState label="Loading store…" />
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
    <>
      <PageHeader
        title={store.data.name}
        description={store.data.address}
        breadcrumb={
          <Link to={routes.merchants} className="hover:text-foreground">
            Merchants
          </Link>
        }
        actions={
          <>
            <OpenStatusBadge isOpen={store.data.isOpen} />
            <Button size="sm" variant="outline" asChild>
              <Link to={routes.cart}>
                <ShoppingBag className="size-4" />
                Cart
                {cart.data && cart.data.items.length > 0 ? ` (${cart.data.items.length})` : ''}
              </Link>
            </Button>
          </>
        }
      />

      {cartHasOtherStore ? (
        <p className="rounded-md border border-warning/40 bg-warning/10 px-4 py-2 text-sm">
          Your cart holds items from another store. A cart can only contain one store&apos;s items —
          clear it before adding these.
        </p>
      ) : null}

      {categories.isLoading ? (
        <LoadingState label="Loading categories…" />
      ) : categories.error ? (
        <ErrorState
          message={errorMessage(categories.error)}
          onRetry={() => void categories.refetch()}
        />
      ) : (
        <Tabs value={activeCategory} onValueChange={setActiveCategory}>
          <TabsList>
            <TabsTrigger value="all">All</TabsTrigger>
            {(categories.data ?? []).map((category) => (
              <TabsTrigger key={category.id} value={category.id}>
                {category.name}
              </TabsTrigger>
            ))}
          </TabsList>

          <TabsContent value={activeCategory}>
            {products.isLoading ? (
              <LoadingState label="Loading products…" />
            ) : products.error ? (
              <ErrorState
                message={errorMessage(products.error)}
                onRetry={() => void products.refetch()}
              />
            ) : products.data && products.data.items.length === 0 ? (
              <EmptyState
                icon={UtensilsCrossed}
                title="No products here"
                description="This store has not published products in this category yet."
              />
            ) : (
              <>
                <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                  {(products.data?.items ?? []).map((product) => (
                    <article
                      key={product.id}
                      className={cn(
                        'flex flex-col gap-2 rounded-lg border border-border bg-card p-4',
                        !product.isAvailable && 'opacity-60',
                      )}
                    >
                      <div className="flex items-start justify-between gap-2">
                        <Link
                          to={`/products/${product.id}`}
                          className="font-medium hover:text-primary"
                        >
                          {product.name}
                        </Link>
                        <AvailabilityBadge isAvailable={product.isAvailable} />
                      </div>

                      <p className="line-clamp-2 text-sm text-muted-foreground">
                        {product.description}
                      </p>

                      <div className="mt-1 flex items-center justify-between gap-2">
                        <span className="text-sm font-semibold">{formatCurrency(product.price)}</span>
                        <Button
                          size="sm"
                          disabled={!product.isAvailable || addToCart.isPending}
                          onClick={() => add(product.id, product.name)}
                        >
                          Add
                        </Button>
                      </div>
                    </article>
                  ))}
                </div>

                {products.data && products.data.totalPages > 0 ? (
                  <Pagination
                    page={products.data.page}
                    totalPages={products.data.totalPages}
                    totalCount={products.data.totalCount}
                    onPageChange={setPage}
                  />
                ) : null}
              </>
            )}
          </TabsContent>
        </Tabs>
      )}
    </>
  )
}
