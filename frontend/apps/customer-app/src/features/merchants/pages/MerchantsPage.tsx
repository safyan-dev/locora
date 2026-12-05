import { ArrowRight, Clock3, MapPin, Store as StoreIcon } from 'lucide-react'
import { useMemo } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { merchantTypeLabels, type Merchant } from '@locora/types'
import { EmptyState, ErrorState, OpenStatusBadge, Skeleton, Thumbnail } from '@locora/ui'
import { useMerchants } from '../hooks/useMerchants'
import { useOpenStore } from '@/features/marketplace/hooks/useSellers'
import { CategoryRail } from '@/layouts/components/CategoryRail'
import { useRecentlyViewed } from '@/lib/useRecentlyViewed'
import { MerchantTile } from '@/features/marketplace/components/MerchantTile'

/** Cards per rail: fills one desktop row and hints that there is more. */
const RAIL_SIZE = 5

export function MerchantsPage() {
  const [searchParams] = useSearchParams()
  const type = searchParams.get('type') ?? 'all'
  const { data, isLoading, error, refetch } = useMerchants(1, 60)
  const recentIds = useRecentlyViewed()

  const merchants = useMemo(
    () =>
      (data?.items ?? []).filter(
        (merchant) => type === 'all' || String(merchant.merchantType) === type,
      ),
    [data?.items, type],
  )

  const activeTypeLabel =
    type === 'all' ? null : merchantTypeLabels[Number(type) as keyof typeof merchantTypeLabels]

  const recent = useMemo(() => {
    if (recentIds.length === 0) {
      return []
    }

    const byId = new Map((data?.items ?? []).map((merchant) => [merchant.id, merchant]))

    return recentIds
      .map((id) => byId.get(id))
      .filter((merchant): merchant is Merchant => merchant !== undefined)
      .slice(0, RAIL_SIZE)
  }, [recentIds, data?.items])

  const message = error ? errorMessage(error) : null

  return (
    <div className="space-y-8">
      <CategoryRail />

      <header className="space-y-1">
        <h1 className="text-2xl font-semibold tracking-tight">All sellers</h1>
        <p className="text-sm text-muted-foreground">
          {activeTypeLabel
            ? `${activeTypeLabel} stores open for orders right now.`
            : 'Every restaurant, grocer and pharmacy on Locora, in one place.'}
        </p>
      </header>

      {isLoading ? (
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
      ) : error ? (
        <ErrorState message={message ?? 'Something went wrong.'} onRetry={() => void refetch()} />
      ) : merchants.length === 0 ? (
        <EmptyState
          icon={StoreIcon}
          title={
            activeTypeLabel ? `No ${activeTypeLabel.toLowerCase()} stores yet` : 'No stores yet'
          }
          description="Stores appear here when they open on Locora."
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {merchants.map((merchant) => (
            <MerchantGridCard key={merchant.id} merchant={merchant} />
          ))}
        </div>
      )}

      {recent.length > 0 ? (
        <section aria-labelledby="recently-visited" className="space-y-4">
          <h2
            id="recently-visited"
            className="flex items-center gap-2 text-lg font-semibold tracking-tight"
          >
            <Clock3 className="size-4 text-muted-foreground" aria-hidden />
            Recently visited
          </h2>
          <div className="rail -mx-1 gap-4 px-1 pb-1">
            {recent.map((merchant) => (
              <MerchantTile key={merchant.id} merchant={merchant} />
            ))}
          </div>
        </section>
      ) : null}
    </div>
  )
}

/** The full seller card for a grid: cover, description, and the way into its menu. */
function MerchantGridCard({ merchant }: { merchant: Merchant }) {
  const { store } = useOpenStore(merchant.id)

  return (
    <article className="group flex flex-col overflow-hidden rounded-card border border-border bg-card transition-colors hover:border-border-strong">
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
          {store ? <OpenStatusBadge isOpen={store.isOpen} /> : null}
        </div>

        <p className="line-clamp-2 text-sm text-muted-foreground">{merchant.description}</p>

        <div className="mt-auto flex items-center justify-between gap-2 pt-2">
          <span className="flex min-w-0 items-center gap-1 text-xs text-muted-foreground">
            <MapPin className="size-3 shrink-0" aria-hidden />
            <span className="truncate">{store ? store.address : 'No store open'}</span>
          </span>

          {store ? (
            <Link
              to={`/stores/${store.id}`}
              className="inline-flex shrink-0 items-center gap-1 text-sm font-medium text-primary hover:underline"
            >
              Menu
              <ArrowRight className="size-3.5" aria-hidden />
            </Link>
          ) : (
            <span className="inline-flex shrink-0 items-center gap-1 text-xs text-muted-foreground">
              <StoreIcon className="size-3.5" aria-hidden />
              Closed
            </span>
          )}
        </div>
      </div>
    </article>
  )
}
