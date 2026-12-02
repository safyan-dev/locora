import { useEffect, useMemo } from 'react'
import { MapPin, Store as StoreIcon } from 'lucide-react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { cn } from '@locora/utils'
import {
  Button,
  EmptyState,
  ErrorState,
  OpenStatusBadge,
  Skeleton,
  Thumbnail,
} from '@locora/ui'
import { useMerchant, useMerchantStores } from '../hooks/useMerchants'
import { useCart } from '@/features/orders/hooks/useOrders'
import { Breadcrumbs } from '@/features/marketplace/components/Chrome'
import { verticals } from '@/features/marketplace/components/verticalMeta'
import { StorefrontCatalog } from '../components/StorefrontCatalog'
import { rememberMerchant } from '@/lib/recentlyViewed'
import { routes } from '@/app/router/routes'

/**
 * A merchant storefront: header, branch selector, then that branch's catalogue.
 *
 * The selected branch lives in the URL (`?store=`), so a link can point at a specific shop and a
 * refresh keeps the choice. Branch selection determines the catalogue, pricing and availability,
 * because everything below the selector is scoped to the chosen store.
 */
export function MerchantDetailPage() {
  const { merchantId = '' } = useParams()
  const [searchParams, setSearchParams] = useSearchParams()

  const merchant = useMerchant(merchantId)
  const stores = useMerchantStores(merchantId)
  const cart = useCart()

  // Feeds the "recently viewed" rails on the marketplace and merchant pages.
  useEffect(() => {
    if (merchant.data) {
      rememberMerchant(merchant.data.id)
    }
  }, [merchant.data])

  const storeList = useMemo(() => stores.data ?? [], [stores.data])

  // Prefer the branch in the URL, then the first open one, then the first at all.
  const selectedStore =
    storeList.find((store) => store.id === searchParams.get('store')) ??
    storeList.find((store) => store.isOpen) ??
    storeList[0]

  const storeId = selectedStore?.id ?? ''

  if (merchant.isLoading) {
    return <StorefrontSkeleton />
  }

  if (merchant.error) {
    return (
      <ErrorState message={errorMessage(merchant.error)} onRetry={() => void merchant.refetch()} />
    )
  }

  if (!merchant.data) {
    return null
  }

  // A failed stores fetch must not read as "this merchant has no stores".
  if (stores.error) {
    return (
      <ErrorState
        title="Could not load this merchant's stores"
        message={errorMessage(stores.error)}
        onRetry={() => void stores.refetch()}
      />
    )
  }

  const data = merchant.data
  const vertical = Object.values(verticals).find((entry) => entry.type === data.merchantType)
  const cartHasOtherStore =
    cart.data !== null && cart.data !== undefined && cart.data.storeId !== storeId

  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: 'Home', to: '/' },
          ...(vertical ? [{ label: vertical.title, to: `/${vertical.slug}` }] : []),
          { label: data.name },
        ]}
      />

      <header className="overflow-hidden rounded-card border border-border bg-card">
        <div className="h-32 sm:h-44">
          <Thumbnail src={data.imageUrl} alt={data.name} decorative className="size-full" />
        </div>

        <div className="flex flex-col gap-4 p-5 sm:flex-row sm:items-start sm:justify-between sm:p-6">
          <div className="min-w-0 space-y-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <h1 className="text-2xl font-semibold tracking-tight">{data.name}</h1>
              {selectedStore ? <OpenStatusBadge isOpen={selectedStore.isOpen} /> : null}
            </div>

            <p className="text-sm text-muted-foreground">
              {vertical?.title ?? 'Store'}
              {data.description ? ` · ${data.description}` : ''}
            </p>

            {selectedStore ? (
              <p className="flex items-center gap-1.5 text-sm text-muted-foreground">
                <MapPin className="size-3.5 shrink-0" aria-hidden />
                {selectedStore.address}
              </p>
            ) : null}
          </div>

          <Button variant="outline" asChild className="shrink-0">
            <Link to={routes.cart}>
              View cart
              {cart.data && cart.data.items.length > 0 ? ` (${cart.data.items.length})` : ''}
            </Link>
          </Button>
        </div>
      </header>

      {stores.isLoading ? (
        <Skeleton className="h-10 w-72" />
      ) : storeList.length > 1 ? (
        <section aria-labelledby="branch-heading" className="space-y-2">
          <h2 id="branch-heading" className="text-sm font-medium text-muted-foreground">
            Choose a branch
          </h2>

          <div className="rail gap-2">
            {storeList.map((branch) => {
              const active = branch.id === storeId

              return (
                <button
                  key={branch.id}
                  type="button"
                  onClick={() => setSearchParams({ store: branch.id }, { replace: true })}
                  aria-pressed={active}
                  className={cn(
                    'flex shrink-0 cursor-pointer items-center gap-2 rounded-control border px-3 py-2 text-sm transition-colors',
                    'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
                    active
                      ? 'border-primary bg-primary-subtle font-medium text-foreground'
                      : 'border-border text-muted-foreground hover:border-border-strong hover:text-foreground',
                  )}
                >
                  {branch.name}
                  <OpenStatusBadge isOpen={branch.isOpen} />
                </button>
              )
            })}
          </div>
        </section>
      ) : null}

      {cartHasOtherStore ? (
        <p className="rounded-control border border-warning/40 bg-warning/10 px-4 py-2 text-sm">
          Your cart holds items from another store. A cart can only contain one store&apos;s items,
          so clear it before adding these.
        </p>
      ) : null}

      {!selectedStore ? (
        <EmptyState
          icon={StoreIcon}
          title="This merchant has no store yet"
          description="A storefront appears here once the merchant publishes a branch."
        />
      ) : (
        // Keyed by branch: switching stores resets the catalogue and its filters together.
        <StorefrontCatalog key={storeId} storeId={storeId} />
      )}
    </div>
  )
}

function StorefrontSkeleton() {
  return (
    <div className="space-y-6" aria-hidden>
      <Skeleton className="h-4 w-48" />
      <div className="overflow-hidden rounded-card border border-border bg-card">
        <Skeleton className="h-40 w-full rounded-none" />
        <div className="space-y-2 p-6">
          <Skeleton className="h-6 w-1/3" />
          <Skeleton className="h-4 w-1/2" />
        </div>
      </div>
      <div className="flex gap-3">
        {Array.from({ length: 6 }).map((_, index) => (
          <div key={index} className="w-[104px] shrink-0 space-y-2">
            <Skeleton className="h-[92px] w-full rounded-card" />
            <Skeleton className="h-3 w-3/4" />
          </div>
        ))}
      </div>
    </div>
  )
}
