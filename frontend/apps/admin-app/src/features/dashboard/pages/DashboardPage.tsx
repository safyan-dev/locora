import {
  ArrowRight,
  Bike,
  CheckCircle2,
  ClipboardList,
  Clock3,
  Store as StoreIcon,
  Wallet,
  XCircle,
} from 'lucide-react'
import { useMemo } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth, Roles } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { cn, formatCurrency } from '@locora/utils'
import { OrderStatus, type OrderSummary } from '@locora/types'
import {
  Button,
  DeliveryStatusBadge,
  ErrorState,
  PageHeader,
  Skeleton,
  StatCard,
} from '@locora/ui'
import { useMerchantOrderFeed } from '@/features/orders/hooks/useMerchantOrderFeed'
import { useMyDeliveries } from '@/features/deliveries/hooks/useDeliveries'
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

export function DashboardPage() {
  const { hasRole, isAuthenticated } = useAuth()
  const navigate = useNavigate()
  const isMerchant = hasRole([Roles.Merchant, Roles.Admin])
  const isCourier = hasRole([Roles.Courier, Roles.Admin])

  const feed = useMerchantOrderFeed()
  const deliveries = useMyDeliveries(isAuthenticated && isCourier)
  const daily = useMemo(() => buildDailyOrderCounts(feed.orders), [feed.orders])

  if (!isAuthenticated) {
    return (
      <>
        <PageHeader title="Overview" description="Sign in to see your operations." />
        <ErrorState
          title="Not signed in"
          message="Sign in to view the merchant and courier dashboards."
          onRetry={() => void navigate(routes.login)}
        />
      </>
    )
  }

  const revenue = feed.orders.reduce((total, order) => total + order.totalAmount, 0)
  const recent = feed.orders.slice(0, 5)

  return (
    <>
      <PageHeader
        title="Overview"
        description="Here's what's happening with your platform today."
      />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Stores"
          value={feed.isLoading ? '—' : feed.stores.length}
          hint={
            feed.merchant ? feed.merchant.name : isMerchant ? 'No merchant linked' : 'Merchant role required'
          }
          icon={StoreIcon}
          isLoading={isMerchant && feed.isLoading}
        />
        <StatCard
          label="Recent orders"
          value={feed.isLoading ? '—' : feed.orders.length}
          hint="Across your stores"
          icon={ClipboardList}
          isLoading={isMerchant && feed.isLoading}
        />
        <StatCard
          label="Pending orders"
          value={feed.isLoading ? '—' : feed.pending.length}
          hint="Awaiting confirmation"
          icon={Clock3}
          isLoading={isMerchant && feed.isLoading}
        />
        <StatCard
          label="Order revenue"
          value={feed.isLoading ? '—' : formatCurrency(revenue)}
          hint="From recent orders"
          icon={Wallet}
          isLoading={isMerchant && feed.isLoading}
        />
      </div>

      {feed.error ? <ErrorState message={errorMessage(feed.error)} onRetry={feed.refetch} /> : null}

      <div className="grid gap-4 lg:grid-cols-[1.6fr_1fr]">
        <section className="rounded-card border border-border bg-card p-5">
          <div className="mb-4 flex items-center justify-between">
            <h2 className="text-sm font-semibold">Orders overview</h2>
            <span className="text-xs text-muted-foreground">Last 7 days</span>
          </div>

          {isMerchant && feed.isLoading ? (
            <Skeleton className="h-48 w-full" />
          ) : (
            <OrdersChart points={daily} />
          )}
        </section>

        <section className="rounded-card border border-border bg-card">
          <div className="flex items-center justify-between border-b border-border px-5 py-3.5">
            <h2 className="text-sm font-semibold">Recent activity</h2>
            <Link to={routes.orders} className="text-xs font-medium text-primary hover:underline">
              See all <span aria-hidden>→</span>
            </Link>
          </div>

          {isMerchant && feed.isLoading ? (
            <div className="space-y-3 p-5" aria-hidden>
              {Array.from({ length: 4 }).map((_, index) => (
                <Skeleton key={index} className="h-10 w-full" />
              ))}
            </div>
          ) : recent.length === 0 ? (
            <p className="px-5 py-6 text-sm text-muted-foreground">
              No activity yet. Orders from your stores appear here.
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
                        <p className="text-xs text-muted-foreground">
                          {relativeTime(order.createdAt)}
                        </p>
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
      </div>

      {isCourier ? (
        <section className="rounded-card border border-border bg-card">
          <div className="flex items-center justify-between border-b border-border px-5 py-3.5">
            <h2 className="text-sm font-semibold">My deliveries</h2>
            <Link to={routes.courier} className="text-xs font-medium text-primary hover:underline">
              Courier page <span aria-hidden>→</span>
            </Link>
          </div>

          {deliveries.isLoading ? (
            <div className="space-y-3 p-5" aria-hidden>
              {Array.from({ length: 3 }).map((_, index) => (
                <Skeleton key={index} className="h-10 w-full" />
              ))}
            </div>
          ) : deliveries.error ? (
            <div className="flex items-center justify-between gap-3 px-5 py-6">
              <p className="text-sm text-muted-foreground">
                Deliveries could not be loaded right now.
              </p>
              <Button size="sm" variant="outline" onClick={() => void deliveries.refetch()}>
                Retry
              </Button>
            </div>
          ) : !deliveries.data || deliveries.data.length === 0 ? (
            <p className="px-5 py-6 text-sm text-muted-foreground">
              No deliveries assigned yet. Assignments appear once dispatch assigns you.
            </p>
          ) : (
            <ul className="divide-y divide-border">
              {deliveries.data.slice(0, 5).map((delivery) => (
                <li key={delivery.id}>
                  <Link
                    to={`/deliveries/${delivery.id}`}
                    className="flex items-center justify-between gap-3 px-5 py-3 transition-colors hover:bg-muted/50"
                  >
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium">{delivery.deliveryAddress}</p>
                      <p className="text-xs text-muted-foreground">
                        Order {delivery.orderId.slice(0, 8)}
                      </p>
                    </div>
                    <DeliveryStatusBadge status={delivery.status} />
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </section>
      ) : null}

      {feed.merchant ? (
        <Link
          to={`/merchants/${feed.merchant.id}`}
          className="flex items-center justify-between rounded-control border border-border bg-card p-4 transition-colors hover:border-primary/40"
        >
          <span className="flex items-center gap-2 text-sm">
            <Bike className="size-4 text-muted-foreground" aria-hidden />
            Manage <strong>{feed.merchant.name}</strong>
            <span className="text-muted-foreground">— profile and stores</span>
          </span>
          <ArrowRight className="size-4 text-muted-foreground" aria-hidden />
        </Link>
      ) : null}
    </>
  )
}
