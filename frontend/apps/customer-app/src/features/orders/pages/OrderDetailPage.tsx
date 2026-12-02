import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import { OrderStatus, DeliveryStatus } from '@locora/types'
import {
  Button,
  ConfirmDialog,
  DeliveryStatusBadge,
  ErrorState,
  LoadingState,
  OrderStatusBadge,
  PageHeader,
} from '@locora/ui'
import { useCancelOrder, useOrder } from '../hooks/useOrders'
import { useOrderDelivery } from '../hooks/useOrderDelivery'

export function OrderDetailPage() {
  const { orderId = '' } = useParams()
  const order = useOrder(orderId)
  const delivery = useOrderDelivery(orderId)
  const cancel = useCancelOrder()
  const [confirmCancel, setConfirmCancel] = useState(false)

  if (order.isLoading) {
    return <LoadingState label="Loading order…" />
  }

  if (order.error) {
    return <ErrorState message={errorMessage(order.error)} onRetry={() => void order.refetch()} />
  }

  if (!order.data) {
    return null
  }

  const data = order.data
  const cancellable = data.status === OrderStatus.Pending || data.status === OrderStatus.Confirmed

  return (
    <>
      <PageHeader
        title={data.orderNumber}
        description={`Placed ${formatDateTime(data.createdAt)}`}
        breadcrumb={
          <Link to="/orders" className="hover:text-foreground">
            My orders
          </Link>
        }
        actions={
          <>
            <OrderStatusBadge status={data.status} />
            {cancellable ? (
              <ConfirmDialog
                trigger={
                  <Button size="sm" variant="outline">
                    Cancel order
                  </Button>
                }
                title="Cancel this order?"
                description="Cancelling is only possible while the order is pending or confirmed."
                confirmLabel="Cancel order"
                open={confirmCancel}
                onOpenChange={setConfirmCancel}
                isPending={cancel.isPending}
                onConfirm={() =>
                  cancel.mutate(orderId, {
                    onSuccess: () => {
                      setConfirmCancel(false)
                      toast.success('Order cancelled')
                    },
                    onError: (mutationError) => toast.error(errorMessage(mutationError)),
                  })
                }
              />
            ) : null}
          </>
        }
      />

      <div className="grid gap-4 lg:grid-cols-[1.4fr_1fr]">
        <section className="rounded-lg border border-border bg-card">
          <h2 className="border-b border-border px-5 py-3 text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Items
          </h2>

          <ul className="divide-y divide-border">
            {data.items.map((item) => (
              <li key={item.id} className="flex items-center justify-between gap-3 px-5 py-3">
                <div className="min-w-0">
                  <p className="font-medium">{item.productName}</p>
                  <p className="text-sm text-muted-foreground">
                    {item.quantity} × {formatCurrency(item.unitPrice)}
                  </p>
                </div>
                <span className="text-sm font-semibold">{formatCurrency(item.lineTotal)}</span>
              </li>
            ))}
          </ul>

          <dl className="space-y-1 border-t border-border px-5 py-3 text-sm">
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Subtotal</dt>
              <dd>{formatCurrency(data.subtotal)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Delivery fee</dt>
              <dd>{formatCurrency(data.deliveryFee)}</dd>
            </div>
            <div className="flex justify-between font-semibold">
              <dt>Total</dt>
              <dd>{formatCurrency(data.totalAmount)}</dd>
            </div>
          </dl>
        </section>

        <aside className="space-y-4">
          <section className="rounded-lg border border-border bg-card p-5">
            <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
              Delivery
            </h2>
            <p className="mt-2 text-sm">{data.deliveryAddress}</p>
            {data.customerNotes ? (
              <p className="mt-1 text-sm text-muted-foreground">Note: {data.customerNotes}</p>
            ) : null}
          </section>

          <section className="rounded-lg border border-border bg-card p-5">
            <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
              Tracking
            </h2>

            {delivery.isLoading ? (
              <p className="mt-2 text-sm text-muted-foreground">Checking delivery…</p>
            ) : !delivery.data ? (
              <p className="mt-2 text-sm text-muted-foreground">
                A delivery has not been created for this order yet.
              </p>
            ) : (
              <div className="mt-2 space-y-2">
                <DeliveryStatusBadge status={delivery.data.status} />
                <p className="text-sm text-muted-foreground">
                  {delivery.data.status === DeliveryStatus.Delivered
                    ? `Delivered ${formatDateTime(delivery.data.deliveredAt)}`
                    : `Last update ${formatDateTime(delivery.data.updatedAt)}`}
                </p>

                <ol className="mt-2 space-y-1 text-xs text-muted-foreground">
                  {delivery.data.history.map((entry) => (
                    <li key={entry.id} className="flex justify-between gap-2">
                      <span>{entry.status}</span>
                      <span>{formatDateTime(entry.createdAt)}</span>
                    </li>
                  ))}
                </ol>
              </div>
            )}
          </section>
        </aside>
      </div>
    </>
  )
}
