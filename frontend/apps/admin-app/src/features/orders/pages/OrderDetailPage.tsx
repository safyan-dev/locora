import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { errorMessage } from '@locora/api-client'
import { formatCurrency, formatDateTime } from '@locora/utils'
import {
  Button,
  ConfirmDialog,
  ErrorState,
  LoadingState,
  OrderStatusBadge,
  PageHeader,
} from '@locora/ui'
import { availableActions, useAdminOrder, useOrderTransitions } from '../hooks/useOrders'

export function OrderDetailPage() {
  const { orderId = '' } = useParams()
  const order = useAdminOrder(orderId)
  const transitions = useOrderTransitions(orderId)
  const [confirmReject, setConfirmReject] = useState(false)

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
  const actions = availableActions(data.status)

  const run = (
    mutation: { mutate: (variables: undefined, options?: { onSuccess?: () => void; onError?: (error: unknown) => void }) => void },
    message: string,
  ) =>
    mutation.mutate(undefined, {
      onSuccess: () => toast.success(message),
      onError: (error) => toast.error(errorMessage(error)),
    })

  return (
    <>
      <PageHeader
        title={data.orderNumber}
        description={`Placed ${formatDateTime(data.createdAt)}`}
        breadcrumb={
          <Link to={`/stores/${data.storeId}/orders`} className="hover:text-foreground">
            Store orders
          </Link>
        }
        actions={<OrderStatusBadge status={data.status} />}
      />

      <div className="grid gap-4 lg:grid-cols-[1.4fr_1fr]">
        <section className="rounded-card border border-border bg-card">
          <h2 className="border-b border-border px-5 py-3 text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Items
          </h2>
          <ul className="divide-y divide-border">
            {data.items.map((item) => (
              <li key={item.id} className="flex items-center justify-between gap-3 px-5 py-3">
                <div>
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
          <section className="rounded-card border border-border bg-card p-5">
            <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
              Fulfilment
            </h2>
            <p className="mt-2 text-sm">{data.deliveryAddress}</p>
            {data.customerNotes ? (
              <p className="mt-1 text-sm text-muted-foreground">Note: {data.customerNotes}</p>
            ) : null}
          </section>

          <section className="rounded-card border border-border bg-card p-5">
            <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
              Actions
            </h2>

            <div className="mt-3 flex flex-wrap gap-2">
              <Button
                size="sm"
                disabled={!actions.confirm}
                isLoading={transitions.confirm.isPending}
                onClick={() => run(transitions.confirm, 'Order confirmed')}
              >
                Confirm
              </Button>
              <ConfirmDialog
                trigger={
                  <Button
                    size="sm"
                    variant="destructive"
                    disabled={!actions.reject}
                    isLoading={transitions.reject.isPending}
                  >
                    Reject
                  </Button>
                }
                title="Reject this order?"
                description="The store declines the order and the customer is notified. This cannot be undone."
                confirmLabel="Reject order"
                open={confirmReject}
                onOpenChange={setConfirmReject}
                isPending={transitions.reject.isPending}
                onConfirm={() =>
                  transitions.reject.mutate(undefined, {
                    onSuccess: () => {
                      setConfirmReject(false)
                      toast.success('Order rejected')
                    },
                    onError: (error) => toast.error(errorMessage(error)),
                  })
                }
              />
              <Button
                size="sm"
                variant="outline"
                disabled={!actions.preparing}
                isLoading={transitions.preparing.isPending}
                onClick={() => run(transitions.preparing, 'Order preparing')}
              >
                Preparing
              </Button>
              <Button
                size="sm"
                variant="outline"
                disabled={!actions.ready}
                isLoading={transitions.ready.isPending}
                onClick={() => run(transitions.ready, 'Order ready')}
              >
                Ready
              </Button>
            </div>

            <p className="mt-3 text-xs text-muted-foreground">
              Only transitions allowed by the current status are enabled.
            </p>
          </section>
        </aside>
      </div>
    </>
  )
}
