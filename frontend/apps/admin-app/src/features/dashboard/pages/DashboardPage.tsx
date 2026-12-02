import { Bike, ClipboardList, Store, Tags } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useAuth, Roles } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { merchantStatusLabels, OrderStatus } from '@locora/types'
import {
  ErrorState,
  LoadingState,
  MerchantStatusBadge,
  PageHeader,
  StatCard,
} from '@locora/ui'
import { useMerchants, useMyMerchant } from '@/features/merchants/hooks/useMerchants'
import { useStoreOrders } from '@/features/orders/hooks/useOrders'
import { useMyDeliveries } from '@/features/deliveries/hooks/useDeliveries'

export function DashboardPage() {
  const { hasRole, isAuthenticated } = useAuth()
  const isMerchant = hasRole([Roles.Merchant, Roles.Admin])
  const isCourier = hasRole([Roles.Courier, Roles.Admin])

  const merchants = useMerchants()
  const mine = useMyMerchant()
  const deliveries = useMyDeliveries(isAuthenticated && isCourier)
  const orders = useStoreOrders(mine.data?.id ?? '', 1, 5)

  if (!isAuthenticated) {
    return (
      <>
        <PageHeader title="Dashboard" description="Sign in to see your operations." />
        <ErrorState
          title="Not signed in"
          message="Sign in to view the merchant and courier dashboards."
          onRetry={() => window.location.assign('/login')}
        />
      </>
    )
  }

  const activeMerchants =
    merchants.data?.items.filter((merchant) => merchantStatusLabels[merchant.status] === 'Active').length ??
    0

  const pendingOrders =
    orders.data?.items.filter((order) => order.status === OrderStatus.Pending).length ?? 0

  return (
    <>
      <PageHeader
        title="Dashboard"
        description="Live state from the merchant, order and delivery services."
      />

      {merchants.error && isMerchant ? (
        <ErrorState message={errorMessage(merchants.error)} onRetry={() => void merchants.refetch()} />
      ) : null}

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label="Active merchants"
          value={activeMerchants}
          hint={merchants.data ? `${merchants.data.totalCount} total` : undefined}
          icon={Store}
          isLoading={isMerchant && merchants.isLoading}
        />
        <StatCard
          label="My merchant"
          value={mine.data ? mine.data.name : '—'}
          hint={mine.data ? merchantStatusLabels[mine.data.status] : 'No merchant linked'}
          icon={Tags}
          isLoading={isMerchant && mine.isLoading}
        />
        <StatCard
          label="Pending orders"
          value={pendingOrders}
          hint={orders.data ? `latest ${orders.data.items.length} of ${orders.data.totalCount}` : undefined}
          icon={ClipboardList}
          isLoading={isMerchant && orders.isLoading}
        />
        <StatCard
          label="My deliveries"
          value={deliveries.data ? deliveries.data.length : '—'}
          hint={isCourier ? 'Assigned to you' : 'Courier role required'}
          icon={Bike}
          isLoading={isCourier && deliveries.isLoading}
        />
      </div>

      {mine.data ? (
        <section className="space-y-2">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            My merchant
          </h2>
          <div className="flex flex-wrap items-center gap-3 rounded-lg border border-border bg-card p-4">
            <Link to={`/merchants/${mine.data.id}`} className="font-medium hover:text-primary">
              {mine.data.name}
            </Link>
            <MerchantStatusBadge status={mine.data.status} />
            <Link
              to={`/merchants/${mine.data.id}/stores`}
              className="text-sm text-muted-foreground hover:text-foreground"
            >
              Manage stores →
            </Link>
          </div>
        </section>
      ) : null}

      {deliveries.isLoading && isCourier ? <LoadingState label="Loading deliveries…" /> : null}
    </>
  )
}
