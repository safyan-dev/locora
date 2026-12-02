import { ArrowRight, Clock3, LayoutGrid, Store as StoreIcon } from 'lucide-react'
import { useMemo } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@locora/api-client'
import { merchantTypeLabels, type Merchant } from '@locora/types'
import { Button, EmptyState, ErrorState, Skeleton } from '@locora/ui'
import { useMerchants } from '../hooks/useMerchants'
import { CategoryRail } from '@/layouts/components/CategoryRail'
import { useRecentlyViewed } from '@/lib/useRecentlyViewed'
import { routes } from '@/app/router/routes'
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

  const filtered = type !== 'all'
  const message = error ? errorMessage(error) : null

  return (
    <div className="space-y-10">
      <CategoryRail />

      {filtered ? (
        <MerchantRail
          id="category-results"
          title={`${activeTypeLabel} stores`}
          description={`Everything open for ${activeTypeLabel?.toLowerCase()} orders right now.`}
          merchants={merchants}
          isLoading={isLoading}
          error={message}
          onRetry={() => void refetch()}
          emptyLabel={`No ${activeTypeLabel?.toLowerCase()} stores yet`}
        />
      ) : (
        <>
          <HomeBanner />

          <MerchantRail
            id="top-stores"
            title="Top stores"
            description="All sellers on the platform."
            merchants={merchants.slice(0, RAIL_SIZE)}
            isLoading={isLoading}
            error={message}
            onRetry={() => void refetch()}
            seeAllHref={routes.merchants}
            emptyLabel="No stores yet"
          />

          {recent.length > 0 ? (
            <MerchantRail
              id="recently-viewed"
              title="Recently visited"
              description="Pick up where you left off."
              merchants={recent}
              isLoading={false}
              icon={<Clock3 className="size-4 text-muted-foreground" aria-hidden />}
            />
          ) : null}

          {merchants.length > RAIL_SIZE ? (
            <MerchantRail
              id="more-stores"
              title="More to explore"
              merchants={merchants.slice(RAIL_SIZE, RAIL_SIZE * 2)}
              isLoading={false}
            />
          ) : null}
        </>
      )}
    </div>
  )
}

function HomeBanner() {
  return (
    <section className="overflow-hidden rounded-card border border-border bg-primary-subtle">
      <div className="flex items-center gap-8 px-6 py-8 sm:px-10 sm:py-10">
        <div className="max-w-lg space-y-3">
          <p className="text-xs font-semibold uppercase tracking-wide text-primary">Local, delivered</p>
          <h1 className="text-3xl font-bold leading-tight tracking-tight">Good food, good mood.</h1>
          <p className="text-sm text-muted-foreground sm:text-base">
            Restaurants, grocers and pharmacies near you, picked up and dropped off by local
            couriers.
          </p>
          <Button asChild>
            <Link to={routes.merchants}>
              Browse stores
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
        </div>

        <div className="ml-auto hidden shrink-0 lg:block" aria-hidden>
          <div className="flex size-40 items-center justify-center rounded-pill bg-primary/10">
            <div className="flex size-28 items-center justify-center rounded-pill bg-primary/15">
              <LayoutGrid className="size-12 text-primary" />
            </div>
          </div>
        </div>
      </div>
    </section>
  )
}

function MerchantRail({
  id,
  title,
  description,
  merchants,
  isLoading,
  error,
  onRetry,
  seeAllHref,
  emptyLabel,
  icon,
}: {
  id: string
  title: string
  description?: string
  merchants: Merchant[]
  isLoading: boolean
  error?: string | null
  onRetry?: () => void
  seeAllHref?: string | undefined
  emptyLabel?: string
  icon?: React.ReactNode
}) {
  return (
    <section aria-labelledby={id} className="space-y-4">
      <div className="flex items-end justify-between gap-4">
        <div className="min-w-0">
          <h2 id={id} className="flex items-center gap-2 text-lg font-semibold tracking-tight">
            {icon}
            {title}
          </h2>
          {description ? <p className="mt-0.5 text-sm text-muted-foreground">{description}</p> : null}
        </div>

        {seeAllHref ? (
          <Link to={seeAllHref} className="shrink-0 text-sm font-medium text-primary hover:underline">
            See all <span aria-hidden>→</span>
          </Link>
        ) : null}
      </div>

      {isLoading ? (
        <RailSkeleton />
      ) : error ? (
        <ErrorState message={error} onRetry={onRetry} />
      ) : merchants.length === 0 ? (
        <EmptyState
          icon={StoreIcon}
          title={emptyLabel ?? 'Nothing here yet'}
          description="Try another category."
        />
      ) : (
        <div className="rail -mx-1 gap-4 px-1 pb-1">
          {merchants.map((merchant) => (
            <MerchantTile key={merchant.id} merchant={merchant} />
          ))}
        </div>
      )}
    </section>
  )
}

function RailSkeleton() {
  return (
    <div className="rail -mx-1 gap-4 px-1 pb-1" aria-hidden>
      {Array.from({ length: RAIL_SIZE }).map((_, index) => (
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
