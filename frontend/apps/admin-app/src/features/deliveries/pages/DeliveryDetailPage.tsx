import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { toast } from 'sonner'
import { useAuth, Roles } from '@locora/auth'
import { errorMessage } from '@locora/api-client'
import { formatDateTime } from '@locora/utils'
import { DeliveryStatus, deliveryStatusLabels } from '@locora/types'
import {
  Button,
  ConfirmDialog,
  DeliveryStatusBadge,
  EmptyState,
  ErrorState,
  Label,
  LoadingState,
  PageHeader,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@locora/ui'
import { fetchCouriers } from '../api/deliveries.api'
import { useDelivery, useDeliveryActions } from '../hooks/useDeliveries'

export function DeliveryDetailPage() {
  const { deliveryId = '' } = useParams()
  const delivery = useDelivery(deliveryId)
  const actions = useDeliveryActions(deliveryId)
  const { hasRole } = useAuth()
  const isAdmin = hasRole([Roles.Admin])
  const [courierId, setCourierId] = useState('')
  const [confirmFailed, setConfirmFailed] = useState(false)
  const couriers = useQuery({
    queryKey: ['admin', 'couriers'] as const,
    queryFn: fetchCouriers,
    enabled: isAdmin,
  })

  if (delivery.isLoading) {
    return <LoadingState label="Loading delivery…" />
  }

  if (delivery.error) {
    return <ErrorState message={errorMessage(delivery.error)} onRetry={() => void delivery.refetch()} />
  }

  if (!delivery.data) {
    return null
  }

  const data = delivery.data
  const run = (mutation: { mutate: (v: undefined, o?: { onSuccess?: () => void; onError?: (e: unknown) => void }) => void }, message: string) =>
    mutation.mutate(undefined, {
      onSuccess: () => toast.success(message),
      onError: (error) => toast.error(errorMessage(error)),
    })

  return (
    <>
      <PageHeader
        title={`Delivery ${data.id.slice(0, 8)}`}
        description={`For order ${data.orderId}`}
        breadcrumb={
          <Link to="/courier" className="hover:text-foreground">
            Courier
          </Link>
        }
        actions={<DeliveryStatusBadge status={data.status} />}
      />

      <div className="grid gap-4 lg:grid-cols-[1.2fr_1fr]">
        <section className="rounded-card border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Route
          </h2>
          <dl className="mt-2 space-y-2 text-sm">
            <div>
              <dt className="text-muted-foreground">Pickup</dt>
              <dd>{data.pickupAddress}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground">Deliver to</dt>
              <dd>{data.deliveryAddress}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground">Courier</dt>
              <dd>
                {data.courierName
                  ? `${data.courierName}${data.courierPhoneNumber ? ` · ${data.courierPhoneNumber}` : ''}`
                  : 'Unassigned'}
              </dd>
            </div>
          </dl>
        </section>

        <section className="rounded-card border border-border bg-card p-5">
          <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
            Actions
          </h2>

          {data.status === DeliveryStatus.Pending ? (
            isAdmin ? (
              <div className="mt-3 space-y-2">
                <Label htmlFor="courier-id">Courier</Label>
                {couriers.isLoading ? (
                  <p className="text-sm text-muted-foreground">Loading couriers…</p>
                ) : couriers.error ? (
                  <p className="text-sm text-destructive">
                    Couriers could not be loaded. Retry from the courier page.
                  </p>
                ) : (couriers.data ?? []).length === 0 ? (
                  <p className="text-sm text-muted-foreground">
                    No couriers registered yet. A courier registers from their own console.
                  </p>
                ) : (
                  <>
                    <Select
                      value={courierId}
                      onValueChange={setCourierId}
                    >
                      <SelectTrigger id="courier-id">
                        <SelectValue placeholder="Choose a courier" />
                      </SelectTrigger>
                      <SelectContent>
                        {(couriers.data ?? []).map((courier) => (
                          <SelectItem
                            key={courier.id}
                            value={courier.id}
                            disabled={!courier.isAvailable}
                          >
                            {courier.name}
                            {courier.isAvailable ? '' : ' (unavailable)'}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                    <Button
                      size="sm"
                      disabled={!courierId || actions.assign.isPending}
                      onClick={() =>
                        actions.assign.mutate(courierId, {
                          onSuccess: () => toast.success('Courier assigned'),
                          onError: (error) => toast.error(errorMessage(error)),
                        })
                      }
                    >
                      Assign courier
                    </Button>
                  </>
                )}
              </div>
            ) : (
              <p className="mt-3 text-sm text-muted-foreground">
                Waiting for dispatch to assign a courier.
              </p>
            )
          ) : (
            <div className="mt-3 flex flex-wrap gap-2">
              <Button
                size="sm"
                disabled={data.status !== DeliveryStatus.Assigned || actions.pickUp.isPending}
                onClick={() => run(actions.pickUp, 'Picked up')}
              >
                Picked up
              </Button>
              <Button
                size="sm"
                variant="outline"
                disabled={data.status !== DeliveryStatus.PickedUp}
                isLoading={actions.inTransit.isPending}
                onClick={() => run(actions.inTransit, 'In transit')}
              >
                In transit
              </Button>
              <Button
                size="sm"
                disabled={data.status !== DeliveryStatus.InTransit}
                isLoading={actions.delivered.isPending}
                onClick={() => run(actions.delivered, 'Delivered')}
              >
                Delivered
              </Button>
              <ConfirmDialog
                trigger={
                  <Button
                    size="sm"
                    variant="destructive"
                    disabled={
                      data.status !== DeliveryStatus.Assigned &&
                      data.status !== DeliveryStatus.PickedUp &&
                      data.status !== DeliveryStatus.InTransit
                    }
                    isLoading={actions.failed.isPending}
                  >
                    Failed
                  </Button>
                }
                title="Mark this delivery as failed?"
                description="The delivery stops moving and the failure is recorded. This cannot be undone."
                confirmLabel="Mark failed"
                open={confirmFailed}
                onOpenChange={setConfirmFailed}
                isPending={actions.failed.isPending}
                onConfirm={() =>
                  actions.failed.mutate('Marked failed from admin', {
                    onSuccess: () => {
                      setConfirmFailed(false)
                      toast.success('Delivery failed')
                    },
                    onError: (error) => toast.error(errorMessage(error)),
                  })
                }
              />
            </div>
          )}
        </section>
      </div>

      <section className="rounded-card border border-border bg-card p-5">
        <h2 className="text-sm font-semibold uppercase tracking-wide text-muted-foreground">
          History
        </h2>
        {data.history.length === 0 ? (
          <EmptyState
            title="No history yet"
            description="Status changes appear here as the delivery moves along."
          />
        ) : (
          <ol className="mt-3 space-y-2 text-sm">
            {data.history.map((entry) => (
              <li key={entry.id} className="flex items-center justify-between gap-3">
                <span>{deliveryStatusLabels[entry.status]}</span>
                <span className="text-muted-foreground">{formatDateTime(entry.createdAt)}</span>
              </li>
            ))}
          </ol>
        )}
      </section>
    </>
  )
}
