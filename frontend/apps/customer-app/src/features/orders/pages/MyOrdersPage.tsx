import { ArrowRight, ClipboardList, ReceiptText } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import {
  Button,
  EmptyState,
  ErrorState,
  OrderStatusBadge,
  PageHeader,
  Pagination,
  Skeleton,
} from '@locora/ui'
import { useMyOrders } from '../hooks/useOrders'
import { routes } from '@/app/router/routes'

export function MyOrdersPage() {
  const [page, setPage] = useState(1)
  const orders = useMyOrders(page)
  const navigate = useNavigate()
  const { isAuthenticated } = useAuth()

  if (!isAuthenticated) {
    return (
      <>
        <PageHeader title="My orders" description="Everything you have ordered." />
        <div className="flex flex-col items-center gap-3 rounded-control border border-dashed border-border bg-muted/30 px-6 py-14 text-center">
          <span className="flex size-11 items-center justify-center rounded-full bg-muted text-muted-foreground">
            <ClipboardList className="size-5" aria-hidden />
          </span>
          <p className="font-medium">Sign in to see your orders</p>
          <p className="max-w-sm text-sm text-muted-foreground">
            Your order history is tied to your account. You can keep browsing and building a cart
            without signing in.
          </p>
          <Button
            size="sm"
            onClick={() => void navigate(routes.login, { state: { from: routes.orders } })}
          >
            Sign in
          </Button>
        </div>
      </>
    )
  }

  if (orders.data && orders.data.items.length === 0) {
    return (
      <>
        <PageHeader title="My orders" description="Everything you have ordered." />
        <EmptyState
          icon={ClipboardList}
          title="No orders yet"
          description="Place your first order from a store page."
          action={{ label: 'Browse merchants', onClick: () => void navigate(routes.merchants) }}
        />
      </>
    )
  }

  return (
    <>
      <PageHeader title="My orders" description="Everything you have ordered." />

      {orders.isLoading ? (
        <div className="space-y-3" aria-hidden>
          {Array.from({ length: 4 }).map((_, index) => (
            <Skeleton key={index} className="h-20 w-full rounded-control" />
          ))}
        </div>
      ) : orders.error ? (
        <ErrorState
          message={errorMessage(orders.error)}
          onRetry={() => void orders.refetch()}
        />
      ) : (
        <>
          <ul className="space-y-3">
            {(orders.data?.items ?? []).map((order) => (
              <li key={order.id}>
                <Link
                  to={`/orders/${order.id}`}
                  className="flex flex-col gap-3 rounded-control border border-border bg-card p-4 transition-colors hover:border-border-strong focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="flex min-w-0 items-start gap-3">
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-control bg-muted text-muted-foreground">
                      <ReceiptText className="size-4" aria-hidden />
                    </span>
                    <div className="min-w-0">
                      <p className="truncate font-medium">{order.orderNumber}</p>
                      <p className="text-sm text-muted-foreground">
                        Placed {formatDateTime(order.createdAt)}
                      </p>
                    </div>
                  </div>

                  <div className="flex items-center gap-3 sm:gap-6">
                    <OrderStatusBadge status={order.status} />
                    <span className="font-semibold">{formatCurrency(order.totalAmount)}</span>
                    <ArrowRight
                      className="size-4 shrink-0 text-muted-foreground"
                      aria-hidden
                    />
                  </div>
                </Link>
              </li>
            ))}
          </ul>

          {orders.data && orders.data.totalPages > 0 ? (
            <Pagination
              page={orders.data.page}
              totalPages={orders.data.totalPages}
              totalCount={orders.data.totalCount}
              onPageChange={setPage}
            />
          ) : null}
        </>
      )}
    </>
  )
}
