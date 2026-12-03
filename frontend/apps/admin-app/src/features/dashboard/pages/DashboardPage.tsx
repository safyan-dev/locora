import {
  ArrowRight,
  CheckCircle2,
  ClipboardList,
  Clock3,
  Store as StoreIcon,
  Wallet,
  XCircle,
} from 'lucide-react'
import { useMemo } from 'react'
import { Link, Navigate } from 'react-router-dom'
import { useAuth, Roles } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { cn, formatCurrency } from '@locora/utils'
import { OrderStatus, type OrderSummary } from '@locora/types'
import {
  ErrorState,
  PageHeader,
  Skeleton,
  StatCard,
} from '@locora/ui'
import {
  useAdminOrderFeed,
  useMerchantOrderFeed,
} from '@/features/orders/hooks/useMerchantOrderFeed'
import { useStores } from '@/features/merchants/hooks/useStores'
import { OrdersChart } from '../components/OrdersChart'
import { buildDailyOrderCounts } from '../components/ordersChartData'
import { routes } from '@/app/router/routes'

function relativeTime(iso: string): string {
  const minutes = Math.round((Date.now() - new Date(iso).getTime()) / 60_000)

  if (minutes < 1) {
    return 'just now'
  }

  if (minutes < 60) {
    return `${minutes} min ago`
  }

  const hours = Math.round(minutes / 60)

  if (hours < 24) {
    return `${hours} h ago`
  }

  return `${Math.round(hours / 24)} d ago`
}

function activityIcon(order: OrderSummary) {
  if (order.status === OrderStatus.Ready) {
    return { Icon: CheckCircle2, tone: 'bg-success/10 text-success' }
  }

  if (order.status === OrderStatus.Cancelled || order.status === OrderStatus.Rejected) {
    return { Icon: XCircle, tone: 'bg-destructive/10 text-destructive' }
  }

  return { Icon: Clock3, tone: 'bg-primary/10 text-primary' }
}

/**
 * Role-selected overview: admins get platform-wide numbers, merchants their own stores'
 * numbers, couriers are sent straight to their delivery desk.
 */
export function DashboardPage() {
  const { hasRole, isAuthenticated } = useAuth()

  if (!isAuthenticated) {
    return (
      <>
        <PageHeader title="Overview" description="Sign in to see your operations." />
        <ErrorState
          title="Not signed in"
          message="Sign in to view the operations dashboard."
        />
      </>
    )
  }

  if (!hasRole([Roles.Admin, Roles.Merchant])) {
    return <Navigate to={routes.courier} replace />
  }

  return hasRole([Roles.Admin]) ? <AdminDashboard /> : <MerchantDashboard />
}

function ActivityList({ orders }: { orders: OrderSummary[] }) {
  const recent = orders.slice(0, 5)

  return (
    <section className="rounded-card border border-border bg-card">
      <div className="flex items-center justify-between border-b border-border px-5 py-3.5">
        <h2 className="text-sm font-semibold">Recent activity</h2>
        <Link to={routes.orders} className="text-xs font-medium text-primary hover:underline">
          See all <span aria-hidden>→</span>
        </Link>
      </div>

      {recent.length === 0 ? (
        <p className="px-5 py-6 text-sm text-muted-foreground">
          No activity yet. Orders appear here once customers check out.
        </p>
      ) : (
        <ul className="divide-y divide-border">
          {recent.map((order) => {
            const { Icon, tone } = activityIcon(order)

            return (
              <li key={order.id}>
                <Link
                  to={`/orders/${order.id}`}
                  className="flex items-center gap-3 px-5 py-3 transition-colors hover:bg-muted/50"
                >
                  <span className={cn('flex size-8 shrink-0 items-center justify-center rounded-control', tone)}>
                    <Icon className="size-4" aria-hidden />
                  </span>
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm">
                      Order <span className="font-medium">{order.orderNumber}</span>
                    </p>
                    <p className="text-xs text-muted-foreground">{relativeTime(order.createdAt)}</p>
                  </div>
                  <span className="shrink-0 text-sm font-semibold tabular-nums">
                    {formatCurrency(order.totalAmount)}
                  </span>
                </Link>
              </li>
            )
          })}
        </ul>
      )}
    </section>
  )
}

function OrdersOverviewCard({ orders, isLoading }: { orders: OrderSummary[]; isLoading: boolean }) {
  const daily = useMemo(() => buildDailyOrderCounts(orders), [orders])

  return (
    <section className="rounded-card border border-border bg-card p-5">
      <div className="mb-4 flex items-center justify-between">
        <h2 className="text-sm font-semibold">Orders overview</h2>
        <span className="text-xs text-muted-foreground">Last 7 days</span>
      </div>

      {isLoading ? <Skeleton className="h-48 w-full" /> : <OrdersChart points={daily} />}
    </section>
  )
}

/** Admin overview: platform-wide numbers across every store. */
function AdminDashboard() {
  const feed = useAdminOrderFeed()
  const stores = useStores()

  const revenue = useMemo(
    () => feed.orders.reduce((total, order) => total + order.totalAmount, 0),
    [feed.orders],
  )

  return (
    <>
      <PageHeader
        title="Overview"
        description="Here's what's happening across the platform today."
      />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Stores"
          value={stores.isLoading ? '—' : stores.totalCount}
          hint="On the platform"
          icon={StoreIcon}
          isLoading={stores.isLoading}
        />
        <StatCard
          label="Recent orders"
          value={feed.isLoading ? '—' : feed.orders.length}
          hint="Latest 100 across all stores"
          icon={ClipboardList}
          isLoading={feed.isLoading}
        />
        <StatCard
          label="Pending orders"
          value={feed.isLoading ? '—' : feed.pending.length}
          hint="Awaiting confirmation"
          icon={Clock3}
          isLoading={feed.isLoading}
        />
        <StatCard
          label="Order revenue"
          value={feed.isLoading ? '—' : formatCurrency(revenue)}
          hint="From recent orders"
          icon={Wallet}
          isLoading={feed.isLoading}
        />
      </div>

      {feed.error ? <ErrorState message={errorMessage(feed.error)} onRetry={feed.refetch} /> : null}

      <div className="grid gap-4 lg:grid-cols-[1.6fr_1fr]">
        <OrdersOverviewCard orders={feed.orders} isLoading={feed.isLoading} />
        <ActivityList orders={feed.orders} />
      </div>
    </>
  )
}

/** Merchant overview: the signed-in merchant's own stores and their orders. */
function MerchantDashboard() {
  const feed = useMerchantOrderFeed()

  const revenue = feed.orders.reduce((total, order) => total + order.totalAmount, 0)
  const recent = feed.orders.slice(0, 5)

  return (
    <>
      <PageHeader
        title="Overview"
        description="Here's what's happening with your stores today."
      />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Stores"
          value={feed.isLoading ? '—' : feed.stores.length}
          hint={feed.merchant?.name ?? 'No merchant linked'}
          icon={StoreIcon}
          isLoading={feed.isLoading}
        />
        <StatCard
          label="Recent orders"
          value={feed.isLoading ? '—' : feed.orders.length}
          hint="Across your stores"
          icon={ClipboardList}
          isLoading={feed.isLoading}
        />
        <StatCard
          label="Pending orders"
          value={feed.isLoading ? '—' : feed.pending.length}
          hint="Awaiting confirmation"
          icon={Clock3}
          isLoading={feed.isLoading}
        />
        <StatCard
          label="Order revenue"
          value={feed.isLoading ? '—' : formatCurrency(revenue)}
          hint="From recent orders"
          icon={Wallet}
          isLoading={feed.isLoading}
        />
      </div>

      {feed.error ? <ErrorState message={errorMessage(feed.error)} onRetry={feed.refetch} /> : null}

      <div className="grid gap-4 lg:grid-cols-[1.6fr_1fr]">
        <OrdersOverviewCard orders={feed.orders} isLoading={feed.isLoading} />
        <ActivityList orders={recent} />
      </div>

      {feed.merchant ? (
        <Link
          to={`/merchants/${feed.merchant.id}`}
          className="flex items-center justify-between rounded-control border border-border bg-card p-4 transition-colors hover:border-primary/40"
        >
          <span className="flex items-center gap-2 text-sm">
            Manage <strong>{feed.merchant.name}</strong>
            <span className="text-muted-foreground">— profile and stores</span>
          </span>
          <ArrowRight className="size-4 text-muted-foreground" aria-hidden />
        </Link>
      ) : null}
    </>
  )
}
