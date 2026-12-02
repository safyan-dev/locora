import { useState } from 'react'
import { ArrowRight, MapPin, Store as StoreIcon, UtensilsCrossed } from 'lucide-react'
import { Link } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { MerchantType, type Merchant } from '@locora/types'
import { EmptyState, ErrorState, OpenStatusBadge, Skeleton, Thumbnail } from '@locora/ui'
import { useOpenStore, useSellerDirectory } from '../hooks/useSellers'
import { useVerticalProducts } from '../hooks/useVerticalProducts'
import { VerticalHeader } from '../components/Chrome'
import { verticals } from '../components/verticalMeta'
import { MarketplaceProductCard } from '../components/MarketplaceProductCard'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import type { VerticalProduct } from '../hooks/useVerticalProducts'

/** Restaurant discovery: sellers first, then a taste of what they serve. */
export function RestaurantsPage() {
  const directory = useSellerDirectory()
  const menu = useVerticalProducts({ vertical: MerchantType.Restaurant })
  const addToCart = useAddCartItem()
  const [addingId, setAddingId] = useState<string | null>(null)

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

  const restaurants = directory.merchants.filter(
    (merchant) => merchant.merchantType === MerchantType.Restaurant,
  )

  return (
    <div className="space-y-8">
      <VerticalHeader vertical={verticals.restaurants} />

      <section aria-labelledby="restaurants-nearby" className="space-y-4">
        <h2 id="restaurants-nearby" className="text-lg font-semibold tracking-tight">
          Restaurants near you
        </h2>

        {directory.isLoading ? (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3" aria-hidden>
            {Array.from({ length: 6 }).map((_, index) => (
              <div key={index} className="overflow-hidden rounded-card border border-border bg-card">
                <Skeleton className="h-32 w-full rounded-none" />
                <div className="space-y-2 p-4">
                  <Skeleton className="h-4 w-2/3" />
                  <Skeleton className="h-3 w-1/3" />
                </div>
              </div>
            ))}
          </div>
        ) : directory.error ? (
          <ErrorState
            message={errorMessage(directory.error)}
            onRetry={() => void directory.refetch()}
          />
        ) : restaurants.length === 0 ? (
          <EmptyState
            icon={UtensilsCrossed}
            title="No restaurants yet"
            description="Restaurants appear here when they open on Locora."
          />
        ) : (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {restaurants.map((merchant) => (
              <RestaurantCard key={merchant.id} merchant={merchant} />
            ))}
          </div>
        )}
      </section>

      <section aria-labelledby="popular-dishes" className="space-y-4">
        <div className="flex items-end justify-between gap-3">
          <div>
            <h2 id="popular-dishes" className="text-lg font-semibold tracking-tight">
              Popular dishes
            </h2>
            <p className="mt-0.5 text-sm text-muted-foreground">
              Order straight from the menu, without opening a restaurant first.
            </p>
          </div>
          <Link to="/search" className="shrink-0 text-sm font-medium text-primary hover:underline">
            Browse all <span aria-hidden>→</span>
          </Link>
        </div>

        {menu.isLoading ? (
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-5" aria-hidden>
            {Array.from({ length: 5 }).map((_, index) => (
              <div key={index} className="overflow-hidden rounded-card border border-border bg-card">
                <Skeleton className="aspect-[4/3] w-full rounded-none" />
                <div className="space-y-2 p-3">
                  <Skeleton className="h-4 w-4/5" />
                  <Skeleton className="h-3 w-1/2" />
                </div>
              </div>
            ))}
          </div>
        ) : menu.error ? (
          <ErrorState message={errorMessage(menu.error)} onRetry={() => void menu.refetch()} />
        ) : menu.products.length === 0 ? (
          <EmptyState
            icon={UtensilsCrossed}
            title="No dishes yet"
            description="Menus appear here as restaurants publish their products."
          />
        ) : (
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-5">
            {menu.products.slice(0, 5).map((product) => (
              <MarketplaceProductCard
                key={product.id}
                product={product}
                adding={addingId === product.id}
                onAdd={add}
              />
            ))}
          </div>
        )}
      </section>
    </div>
  )
}

function RestaurantCard({ merchant }: { merchant: Merchant }) {
  const { store: open } = useOpenStore(merchant.id)

  return (
    <article
      className="group flex flex-col overflow-hidden rounded-card border border-border bg-card transition-colors hover:border-border-strong"
    >
      <Thumbnail
        src={merchant.imageUrl}
        alt={merchant.name}
        decorative
        className="h-32 w-full transition-transform duration-(--duration-base) ease-(--ease-out) group-hover:scale-[1.03]"
      />

      <div className="flex flex-1 flex-col gap-2 p-4">
        <div className="flex items-start justify-between gap-2">
          <Link
            to={`/merchants/${merchant.id}`}
            className="line-clamp-1 font-medium transition-colors group-hover:text-primary"
          >
            {merchant.name}
          </Link>
          {open ? <OpenStatusBadge isOpen={open.isOpen} /> : null}
        </div>

        <p className="line-clamp-2 text-sm text-muted-foreground">{merchant.description}</p>

        <div className="mt-auto flex items-center justify-between gap-2 pt-2">
          <span className="flex items-center gap-1 text-xs text-muted-foreground">
            <MapPin className="size-3" aria-hidden />
            {open ? open.address : 'No store open'}
          </span>

          {open ? (
            <Link
              to={`/stores/${open.id}`}
              className="inline-flex items-center gap-1 text-sm font-medium text-primary hover:underline"
            >
              Menu
              <ArrowRight className="size-3.5" aria-hidden />
            </Link>
          ) : (
            <span className="inline-flex items-center gap-1 text-xs text-muted-foreground">
              <StoreIcon className="size-3.5" aria-hidden />
              Closed
            </span>
          )}
        </div>
      </div>
    </article>
  )
}
