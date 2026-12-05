import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { CheckCircle2, Repeat } from 'lucide-react'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import { DeliveryStatus, OrderStatus } from '@locora/types'
import {
  Button,
  ConfirmDialog,
  DeliveryStatusBadge,
  ErrorState,
  LoadingState,
  OrderStatusBadge,
  PageHeader,
  Skeleton,
} from '@locora/ui'
import { useAddCartItem, useCancelOrder, useOrder } from '../hooks/useOrders'
import { useOrderDelivery } from '../hooks/useOrderDelivery'
import { OrderTrackingTimeline } from '../components/OrderTrackingTimeline'
import { routes } from '@/app/router/routes'

export function OrderDetailPage() {
  const { orderId = '' } = useParams()
  const order = useOrder(orderId)
  const delivery = useOrderDelivery(orderId)
  const cancel = useCancelOrder()
  const addToCart = useAddCartItem()
  const navigate = useNavigate()
  const [confirmCancel, setConfirmCancel] = useState(false)
  const [reordering, setReordering] = useState(false)
  const location = useLocation()
  const justPlaced = (location.state as { justPlaced?: boolean } | null)?.justPlaced === true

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

  // Reorder pushes the order's lines back into the cart one at a time — sequential, so each
  // optimistic cache update builds on the previous one instead of racing it.
  const reorder = async () => {
    setReordering(true)

    try {
      for (const item of data.items) {
        await addToCart.mutateAsync({
          request: { productId: item.productId, quantity: item.quantity },
          product: { storeId: data.storeId, name: item.productName, price: item.unitPrice },
        })
      }

      toast.success('Items added back to your cart')
      void navigate(routes.cart)
    } catch (error) {
      toast.error(errorMessage(error))
    } finally {
      setReordering(false)
    }
  }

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

            <Button
              size="sm"
              variant="outline"
              disabled={reordering}
              onClick={() => void reorder()}
            >
              <Repeat className="size-4" aria-hidden />
              {reordering ? 'Adding…' : 'Order again'}
            </Button>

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
        {justPlaced ? (
          <div
            className="success-pop flex items-start gap-3 rounded-control border border-success/40 bg-success/10 p-4 lg:col-span-2"
            role="status"
          >
            <CheckCircle2 className="mt-0.5 size-5 shrink-0 text-success" aria-hidden />
            <div>
              <p className="font-medium">Order placed</p>
              <p className="text-sm text-muted-foreground">
                The store has received your order. Track its progress below — delivery updates
                appear here as the courier moves it along.
              </p>
            </div>
          </div>
        ) : null}

        <section className="rounded-card border border-border bg-card">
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
          <section className="overflow-hidden rounded-card border border-border bg-card">
            <h2 className="border-b border-border px-5 py-3 text-sm font-semibold uppercase tracking-wide text-muted-foreground">
              Delivery
            </h2>
            <div className="px-5 py-4">
              <p className="text-sm">{data.deliveryAddress}</p>
              {data.customerNotes ? (
                <p className="mt-1 text-sm text-muted-foreground">Note: {data.customerNotes}</p>
              ) : null}
            </div>
          </section>

          <section className="overflow-hidden rounded-card border border-border bg-card">
            <h2 className="border-b border-border px-5 py-3 text-sm font-semibold uppercase tracking-wide text-muted-foreground">
              Tracking
            </h2>

            <div className="px-5 py-4">
              {delivery.isLoading ? (
                <div className="space-y-3" aria-hidden>
                  <Skeleton className="h-4 w-32" />
                  <Skeleton className="h-4 w-48" />
                  <Skeleton className="h-4 w-40" />
                </div>
              ) : delivery.error ? (
                <div className="flex items-center justify-between gap-3">
                  <p className="text-sm text-muted-foreground">
                    Tracking is unavailable right now.
                  </p>
                  <Button size="sm" variant="outline" onClick={() => void delivery.refetch()}>
                    Retry
                  </Button>
                </div>
              ) : !delivery.data ? (
                <p className="text-sm text-muted-foreground">
                  A delivery has not been created for this order yet. It is created automatically
                  once the order is confirmed.
                </p>
              ) : (
                <div>
                  <DeliveryStatusBadge status={delivery.data.status} />

                  {delivery.data.courierName ? (
                    <div className="mt-3 rounded-control border border-border bg-muted/40 p-3">
                      <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                        Your courier
                      </p>
                      <p className="mt-0.5 text-sm font-medium">{delivery.data.courierName}</p>
                      <a
                        href={`tel:${delivery.data.courierPhoneNumber ?? ''}`}
                        className="text-sm text-primary hover:underline"
                      >
                        {delivery.data.courierPhoneNumber}
                      </a>
                    </div>
                  ) : (
                    <p className="mt-3 text-sm text-muted-foreground">
                      A courier will be assigned once the order is ready to go out.
                    </p>
                  )}

                  {delivery.data.status === DeliveryStatus.Delivered ? (
                    <p className="mt-2 text-sm text-muted-foreground">
                      Delivered {formatDateTime(delivery.data.deliveredAt)}
                    </p>
                  ) : (
                    <p className="mt-2 text-sm text-muted-foreground">
                      Last update {formatDateTime(delivery.data.updatedAt)}
                    </p>
                  )}

                  <OrderTrackingTimeline order={data} delivery={delivery.data} />
                </div>
              )}
            </div>
          </section>
        </aside>
      </div>
    </>
  )
}
