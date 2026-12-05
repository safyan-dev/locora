import { useState } from 'react'
import {
  ArrowRight,
  Clock3,
  PackageSearch,
  Pill,
  ShoppingBasket,
  Sparkles,
  Store as StoreIcon,
  UtensilsCrossed,
} from 'lucide-react'
import { Link } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { MerchantType, merchantTypeLabels, type Merchant } from '@locora/types'
import { Button, EmptyState, ErrorState, Skeleton, Thumbnail } from '@locora/ui'
import { routes } from '@/app/router/routes'
import { useOpenStore, useSellerDirectory } from '../hooks/useSellers'
import { useVerticalProducts, type VerticalProduct } from '../hooks/useVerticalProducts'
import { useAddCartItem } from '@/features/orders/hooks/useOrders'
import { useRecentlyViewed } from '@/lib/useRecentlyViewed'
import { MarketplaceProductCard } from '../components/MarketplaceProductCard'
import { ProductRail } from '../components/ProductRail'
import { MerchantTile } from '../components/MerchantTile'
import { toast } from 'sonner'

const verticalCards = [
  {
    slug: 'restaurants',
    type: MerchantType.Restaurant,
    label: merchantTypeLabels[MerchantType.Restaurant],
    blurb: 'Menus from local kitchens',
    icon: UtensilsCrossed,
    tone: 'text-category-restaurant',
  },
  {
    slug: 'grocery',
    type: MerchantType.Grocery,
    label: merchantTypeLabels[MerchantType.Grocery],
    blurb: 'Everyday essentials',
    icon: ShoppingBasket,
    tone: 'text-category-grocery',
  },
  {
    slug: 'pharmacy',
    type: MerchantType.Pharmacy,
    label: merchantTypeLabels[MerchantType.Pharmacy],
    blurb: 'Health and wellbeing',
    icon: Pill,
    tone: 'text-category-pharmacy',
  },
] as const

export function MarketplaceHomePage() {
  const directory = useSellerDirectory()
  const featured = useVerticalProducts({ vertical: MerchantType.Restaurant })
  const recentIds = useRecentlyViewed()
  const [addingId, setAddingId] = useState<string | null>(null)
  const addToCart = useAddCartItem()

  const recentStores = recentIds
    .map((id) => directory.merchantsById.get(id))
    .filter((merchant): merchant is Merchant => merchant !== undefined)
    .slice(0, 5)

  const popularCategories = featured.categories.slice(0, 8)

  // Products arrive grouped by seller. Interleave so the featured row shows several kitchens
  // rather than five dishes from the same one.
  const featuredRow = (() => {
    const bySeller = new Map<string, typeof featured.products>()

    for (const product of featured.products) {
      const list = bySeller.get(product.storeId) ?? []
      list.push(product)
      bySeller.set(product.storeId, list)
    }

    // Each seller contributes a different position in its own list, so the row shows distinct
    // dishes rather than the first item from everyone.
    const queues = [...bySeller.values()]

    return queues
      .map((queue, sellerIndex) => queue[sellerIndex % queue.length])
      .filter((product): product is NonNullable<typeof product> => product !== undefined)
      .slice(0, 5)
  })()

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
    <div className="space-y-10">
      {/* Hero: one headline, one primary path. Depth lives in the sections below, so the
          first screen stays scannable and the page paints without waiting on any query. */}
      <section
        aria-label="Discover local commerce"
        className="overflow-hidden rounded-card border border-border bg-gradient-to-br from-primary/12 via-card to-card"
      >
        <div className="grid items-center gap-8 p-6 sm:p-10 lg:grid-cols-[1fr_minmax(0,26rem)]">
          <div className="space-y-4">
            <p className="text-2xs font-semibold uppercase tracking-wider text-primary">
              Local commerce, delivered
            </p>
            <h1 className="text-balance text-3xl font-bold tracking-tight sm:text-4xl">
              Everything your neighbourhood sells, brought to your door.
            </h1>
            <p className="max-w-prose text-sm text-muted-foreground sm:text-base">
              Kitchens, grocers and pharmacies on one marketplace — fill a single cart, check out in
              seconds and watch the courier make their way to you.
            </p>
            <div className="flex flex-wrap gap-3 pt-1">
              <Button size="lg" asChild>
                <Link to={routes.restaurants}>
                  <UtensilsCrossed className="size-4" aria-hidden />
                  Browse restaurants
                </Link>
              </Button>
              <Button size="lg" variant="outline" asChild>
                <Link to={routes.merchants}>
                  <StoreIcon className="size-4" aria-hidden />
                  All sellers
                </Link>
              </Button>
            </div>
          </div>

          <Thumbnail
            src="/img/seed/grocery-cover-1.jpg"
            alt="Fresh produce at a local market"
            decorative
            className="hidden h-56 w-full rounded-card border border-border/60 lg:block"
          />
        </div>
      </section>

      {/* Verticals are the primary navigation of a marketplace. */}
      <section aria-label="Shop by vertical">
        <div className="grid gap-3 sm:grid-cols-3">
          {verticalCards.map((vertical) => (
            <Link
              key={vertical.slug}
              to={`/${vertical.slug}`}
              className="group flex items-center gap-4 rounded-card border border-border bg-card p-4 transition-colors hover:border-border-strong focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
            >
              <span className="flex size-12 items-center justify-center rounded-card bg-subtle">
                <vertical.icon className={`size-6 ${vertical.tone}`} aria-hidden />
              </span>
              <span className="min-w-0">
                <span className="block font-medium group-hover:text-primary">{vertical.label}</span>
                <span className="block text-sm text-muted-foreground">{vertical.blurb}</span>
              </span>
              <ArrowRight
                className="ml-auto size-4 shrink-0 text-muted-foreground transition-colors group-hover:text-primary"
                aria-hidden
              />
            </Link>
          ))}
        </div>
      </section>

      {/* Featured products: discovery without opening a store. */}
      <section aria-labelledby="featured-products" className="space-y-4">
        <SectionHeading
          id="featured-products"
          title="Featured today"
          description="Popular dishes from kitchens near you."
          action={
            <Link to="/restaurants" className="text-sm font-medium text-primary hover:underline">
              All restaurants <span aria-hidden>→</span>
            </Link>
          }
        />

        {featured.isLoading ? (
          <ProductSkeletonRow />
        ) : featured.error ? (
          <ErrorState message={errorMessage(featured.error)} onRetry={featured.refetch} />
        ) : featuredRow.length === 0 ? (
          <EmptyState
            icon={UtensilsCrossed}
            title="No dishes yet"
            description="Menus appear here as kitchens publish their products."
          />
        ) : (
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-5">
            {featuredRow.map((product) => (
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

      <ProductRail
        id="new-this-week"
        title="New this week"
        description="Fresh additions to local menus."
        icon={<Sparkles className="size-4 text-muted-foreground" aria-hidden />}
        products={[...featured.products]
          .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
          .slice(0, 5)}
        addingId={addingId}
        onAdd={add}
        isLoading={featured.isLoading}
      />

      {popularCategories.length > 0 ? (
        <section aria-labelledby="popular-categories" className="space-y-4">
          <SectionHeading id="popular-categories" title="Popular categories" />
          <div className="flex flex-wrap gap-2">
            {popularCategories.map(({ id, name }) => (
              <Link
                key={id}
                to={`/search?category=${id}&label=${encodeURIComponent(name)}`}
                className="rounded-pill border border-border px-3 py-1.5 text-sm text-muted-foreground transition-colors hover:border-border-strong hover:text-foreground"
              >
                {name}
              </Link>
            ))}
          </div>
        </section>
      ) : null}

      <section aria-labelledby="featured-stores" className="space-y-4">
        <SectionHeading
          id="featured-stores"
          title="Featured stores"
          description="Sellers open for orders right now."
          action={
            <Link
              to={routes.merchants}
              className="text-sm font-medium text-primary hover:underline"
            >
              All sellers <span aria-hidden>→</span>
            </Link>
          }
        />

        {directory.isLoading ? (
          <StoreSkeletonRow />
        ) : directory.error ? (
          <ErrorState
            message={errorMessage(directory.error)}
            onRetry={() => void directory.refetch()}
          />
        ) : directory.merchants.length === 0 ? (
          <EmptyState
            icon={StoreIcon}
            title="No stores open yet"
            description="Stores appear here once they are active."
          />
        ) : (
          <StoreRow merchants={directory.merchants.slice(0, 5)} />
        )}
      </section>

      {recentStores.length > 0 ? (
        <section aria-labelledby="recently-viewed" className="space-y-4">
          <SectionHeading
            id="recently-viewed"
            title="Recently viewed"
            icon={<Clock3 className="size-4 text-muted-foreground" aria-hidden />}
          />
          <StoreRow merchants={recentStores} />
        </section>
      ) : null}

      <Link
        to="/search"
        className="flex items-center justify-between rounded-card border border-border bg-subtle p-4 transition-colors hover:border-border-strong"
      >
        <span className="flex items-center gap-2 text-sm">
          <PackageSearch className="size-4 text-muted-foreground" aria-hidden />
          Search every product across Locora
        </span>
        <ArrowRight className="size-4 text-muted-foreground" aria-hidden />
      </Link>
    </div>
  )
}

function SectionHeading({
  id,
  title,
  description,
  action,
  icon,
}: {
  id: string
  title: string
  description?: string
  action?: React.ReactNode
  icon?: React.ReactNode
}) {
  return (
    <div className="flex items-end justify-between gap-3">
      <div className="min-w-0">
        <h2 id={id} className="flex items-center gap-2 text-lg font-semibold tracking-tight">
          {icon}
          {title}
        </h2>
        {description ? <p className="mt-0.5 text-sm text-muted-foreground">{description}</p> : null}
      </div>
      {action ? <div className="shrink-0">{action}</div> : null}
    </div>
  )
}

function StoreRow({ merchants }: { merchants: Merchant[] }) {
  return (
    <div className="rail -mx-1 gap-4 px-1 pb-1">
      {merchants.map((merchant) => (
        <StoreTile key={merchant.id} merchant={merchant} />
      ))}
    </div>
  )
}

/** Resolves the seller's open store so the tile can link straight into its menu. */
function StoreTile({ merchant }: { merchant: Merchant }) {
  const { store } = useOpenStore(merchant.id)

  return <MerchantTile merchant={merchant} storeId={store?.id} />
}

function ProductSkeletonRow() {
  return (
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
  )
}

function StoreSkeletonRow() {
  return (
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
  )
}
