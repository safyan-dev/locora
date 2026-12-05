import { useState } from 'react'
import { Minus, Plus, ShoppingBag, Store as StoreIcon } from 'lucide-react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency } from '@locora/utils'
import { AvailabilityBadge, Button, ErrorState, Skeleton, Thumbnail } from '@locora/ui'
import { useProduct, useStoreProducts } from '../hooks/useCatalog'
import { useSellerForStore } from '@/features/marketplace/hooks/useSellers'
import { useMerchant } from '@/features/merchants/hooks/useMerchants'
import { Breadcrumbs } from '@/features/marketplace/components/Chrome'
import { ProductRail } from '@/features/marketplace/components/ProductRail'
import { verticals } from '@/features/marketplace/components/verticalMeta'
import { useAddCartItem, useCart } from '@/features/orders/hooks/useOrders'
import { routes } from '@/app/router/routes'

export function ProductDetailPage() {
  const { productId = '' } = useParams()
  const product = useProduct(productId)
  const seller = useSellerForStore(product.data?.storeId)
  const merchant = useMerchant(seller.merchantId ?? '')
  const addToCart = useAddCartItem()
  const cart = useCart()
  const [quantity, setQuantity] = useState(1)
  const [addingId, setAddingId] = useState<string | null>(null)
  // Same-store cross-sell: one cheap request, the strongest conversion hook on the page.
  const more = useStoreProducts(product.data?.storeId ?? '', { pageSize: 12 })

  if (product.isLoading) {
    return <ProductSkeleton />
  }

  if (product.error) {
    return (
      <ErrorState message={errorMessage(product.error)} onRetry={() => void product.refetch()} />
    )
  }

  if (!product.data) {
    return null
  }

  const item = product.data
  // The seller decides which vertical this product belongs to, for the breadcrumb trail.
  const vertical = Object.values(verticals).find(
    (entry) => entry.type === merchant.data?.merchantType,
  )
  const alreadyInCart = cart.data?.items.some((entry) => entry.productId === item.id) ?? false

  const moreProducts = (more.data?.items ?? [])
    .filter((entry) => entry.id !== item.id && entry.isAvailable)
    .slice(0, 5)
    .map((entry) => ({ ...entry, sellerName: '', storeName: '' }))

  const addMore = (entry: (typeof moreProducts)[number]) => {
    setAddingId(entry.id)

    addToCart.mutate(
      {
        request: { productId: entry.id, quantity: 1 },
        product: { storeId: item.storeId, name: entry.name, price: entry.price },
      },
      {
        onSuccess: () => toast.success(`${entry.name} added to cart`),
        onError: (error) => toast.error(errorMessage(error)),
        onSettled: () => setAddingId(null),
      },
    )
  }

  return (
    <div className="mx-auto max-w-4xl space-y-5">
      <Breadcrumbs
        items={[
          { label: 'Home', to: '/' },
          ...(vertical ? [{ label: vertical.title, to: `/${vertical.slug}` }] : []),
          ...(seller.merchantId
            ? [{ label: seller.store?.name ?? 'Store', to: `/stores/${item.storeId}` }]
            : []),
          { label: item.name },
        ]}
      />

      <div className="grid gap-6 rounded-control border border-border bg-card p-5 sm:grid-cols-[minmax(0,320px)_1fr] sm:p-6">
        <div className="flex aspect-square items-center justify-center overflow-hidden rounded-control bg-gradient-to-br from-primary/12 to-primary/5">
          <Thumbnail src={item.imageUrl} alt={item.name} className="aspect-square w-full" />
        </div>

        <div className="flex flex-col">
          <h1 className="text-2xl font-bold tracking-tight">{item.name}</h1>
          <p className="mt-1 text-xl font-semibold text-primary">{formatCurrency(item.price)}</p>

          {item.description ? (
            <p className="mt-3 text-sm text-muted-foreground">{item.description}</p>
          ) : null}

          <div className="mt-3 flex flex-wrap items-center gap-2">
            <AvailabilityBadge isAvailable={item.isAvailable} />
            <Link
              to={`/stores/${item.storeId}`}
              className="inline-flex items-center gap-1.5 rounded-control border border-border px-2.5 py-1 text-xs text-muted-foreground transition-colors hover:border-border-strong hover:text-foreground"
            >
              <StoreIcon className="size-3.5" aria-hidden />
              Sold by {seller.store?.name ?? 'this store'}
            </Link>
          </div>

          <div className="mt-auto space-y-4 pt-6">
            <div className="flex items-center gap-3">
              <span className="text-sm text-muted-foreground">Quantity</span>
              <div className="flex items-center rounded-md border border-border">
                <Button
                  size="icon"
                  variant="ghost"
                  className="rounded-r-none"
                  aria-label="Decrease quantity"
                  disabled={quantity <= 1}
                  onClick={() => setQuantity((value) => Math.max(1, value - 1))}
                >
                  <Minus className="size-4" />
                </Button>
                <span className="w-9 text-center text-sm font-medium" aria-live="polite">
                  {quantity}
                </span>
                <Button
                  size="icon"
                  variant="ghost"
                  className="rounded-l-none"
                  aria-label="Increase quantity"
                  onClick={() => setQuantity((value) => value + 1)}
                >
                  <Plus className="size-4" />
                </Button>
              </div>
            </div>

            <div className="flex flex-wrap gap-2">
              <Button
                size="lg"
                className="flex-1"
                disabled={!item.isAvailable}
                isLoading={addToCart.isPending}
                loadingText="Adding"
                onClick={() =>
                  addToCart.mutate(
                    {
                      request: { productId: item.id, quantity },
                      product: { storeId: item.storeId, name: item.name, price: item.price },
                    },
                    {
                      onSuccess: () => {
                        toast.success(`${quantity} × ${item.name} added to cart`)
                        setQuantity(1)
                      },
                      onError: (error) => toast.error(errorMessage(error)),
                    },
                  )
                }
              >
                <ShoppingBag className="size-4" />
                {alreadyInCart ? 'Add another' : 'Add to cart'}
              </Button>

              <Button size="lg" variant="outline" asChild>
                <Link to={routes.cart}>View cart</Link>
              </Button>
            </div>

            {!item.isAvailable ? (
              <p className="text-sm text-muted-foreground">
                This item is currently unavailable from the store.
              </p>
            ) : null}
          </div>
        </div>
      </div>

      <ProductRail
        id="more-from-store"
        title={`More from ${seller.store?.name ?? 'this store'}`}
        icon={<StoreIcon className="size-4 text-muted-foreground" aria-hidden />}
        products={moreProducts}
        addingId={addingId}
        onAdd={addMore}
        showSeller={false}
        isLoading={more.isLoading}
      />
    </div>
  )
}

function ProductSkeleton() {
  return (
    <div className="mx-auto max-w-4xl" aria-hidden>
      <Skeleton className="h-4 w-28" />
      <div className="mt-5 grid gap-6 rounded-control border border-border bg-card p-6 sm:grid-cols-[minmax(0,320px)_1fr]">
        <Skeleton className="aspect-square w-full rounded-control" />
        <div className="space-y-3">
          <Skeleton className="h-7 w-2/3" />
          <Skeleton className="h-6 w-24" />
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-4/5" />
          <Skeleton className="h-10 w-48" />
        </div>
      </div>
    </div>
  )
}
