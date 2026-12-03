import { cn, formatDateTime } from '@locora/utils'
import {
  DeliveryStatus,
  OrderStatus,
  type Delivery,
  type DeliveryStatusHistory,
  type Order,
} from '@locora/types'

interface TrackingStep {
  key: string
  label: string
  timestamp: string | null
  notes: string | null
  state: 'done' | 'pending' | 'failed'
}

/**
 * The customer-facing journey of an order, built from the events both services emit:
 * the order pipeline (placed → confirmed → preparing → ready) followed by the delivery
 * pipeline (assigned → picked up → in transit → delivered), with real timestamps from the
 * delivery's status history and pending steps greyed out until they happen.
 */
export function OrderTrackingTimeline({ order, delivery }: { order: Order; delivery: Delivery | null }) {
  const historyByStatus = new Map<DeliveryStatus, DeliveryStatusHistory>()

  for (const entry of delivery?.history ?? []) {
    // First occurrence wins: the earliest time each status was reached.
    if (!historyByStatus.has(entry.status)) {
      historyByStatus.set(entry.status, entry)
    }
  }

  const steps: TrackingStep[] = []

  steps.push({
    key: 'placed',
    label: 'Order placed',
    timestamp: order.createdAt,
    notes: null,
    state: 'done',
  })

  if (order.status === OrderStatus.Rejected || order.status === OrderStatus.Cancelled) {
    steps.push({
      key: 'terminal',
      label: order.status === OrderStatus.Rejected ? 'Rejected by the store' : 'Cancelled',
      timestamp: null,
      notes: null,
      state: 'failed',
    })
  } else {
    const orderPipeline: Array<[OrderStatus, string]> = [
      [OrderStatus.Confirmed, 'Store confirmed'],
      [OrderStatus.Preparing, 'Being prepared'],
      [OrderStatus.Ready, 'Ready for handover'],
    ]

    for (const [status, label] of orderPipeline) {
      steps.push({
        key: label,
        label,
        timestamp: null,
        notes: null,
        state: order.status >= status ? 'done' : 'pending',
      })
    }

    const failed = delivery?.status === DeliveryStatus.Failed
    const deliveryPipeline: Array<[DeliveryStatus, string]> = [
      [DeliveryStatus.Assigned, 'Courier assigned'],
      [DeliveryStatus.PickedUp, 'Picked up'],
      [DeliveryStatus.InTransit, 'In transit'],
    ]

    for (const [status, label] of deliveryPipeline) {
      const entry = historyByStatus.get(status)
      steps.push({
        key: label,
        label,
        timestamp: entry?.createdAt ?? null,
        notes: entry?.notes ?? null,
        state: entry ? 'done' : 'pending',
      })
    }

    if (failed) {
      const entry = historyByStatus.get(DeliveryStatus.Failed)
      steps.push({
        key: 'failed',
        label: 'Delivery failed',
        timestamp: entry?.createdAt ?? null,
        notes: entry?.notes ?? null,
        state: 'failed',
      })
    } else {
      const deliveredEntry = historyByStatus.get(DeliveryStatus.Delivered)
      const delivered = Boolean(deliveredEntry) || delivery?.status === DeliveryStatus.Delivered
      steps.push({
        key: 'delivered',
        label: 'Delivered',
        timestamp: deliveredEntry?.createdAt ?? delivery?.deliveredAt ?? null,
        notes: null,
        state: delivered ? 'done' : 'pending',
      })
    }
  }

  // The most recently completed step is the live one; everything after it is still pending.
  const currentKey = [...steps].reverse().find((step) => step.state === 'done')?.key

  return (
    <ol>
      {steps.map((step, index) => {
        const isLast = index === steps.length - 1
        const isCurrent = step.key === currentKey
        const isFailed = step.state === 'failed'
        const isDone = step.state === 'done'

        return (
          <li key={step.key} className="relative flex gap-3 pb-4 last:pb-0">
            {isLast ? null : (
              <span
                className={cn(
                  'absolute left-[5px] top-4 h-full w-px',
                  isDone ? 'bg-primary/40' : 'bg-border',
                )}
                aria-hidden
              />
            )}

            <span
              className={cn(
                'relative z-10 mt-0.5 size-[11px] shrink-0 rounded-full border-2 bg-background',
                isFailed
                  ? 'border-destructive bg-destructive'
                  : isDone
                    ? 'border-primary bg-primary'
                    : 'border-border',
                isCurrent && !isFailed ? 'ring-4 ring-primary/15' : '',
              )}
              aria-hidden
            />

            <div className="min-w-0">
              <p
                className={cn(
                  'text-sm',
                  isFailed && 'font-medium text-destructive',
                  isCurrent && !isFailed && 'font-medium text-foreground',
                  !isCurrent && !isFailed && (isDone ? 'text-foreground' : 'text-muted-foreground'),
                )}
              >
                {step.label}
                {isCurrent && !isFailed && !isLast ? (
                  <span className="ml-2 rounded-full bg-primary/10 px-2 py-0.5 text-xs font-medium text-primary">
                    Now
                  </span>
                ) : null}
              </p>

              {step.timestamp ? (
                <p className="text-xs text-muted-foreground">{formatDateTime(step.timestamp)}</p>
              ) : null}

              {step.notes ? (
                <p className="mt-0.5 text-xs text-muted-foreground">{step.notes}</p>
              ) : null}
            </div>
          </li>
        )
      })}
    </ol>
  )
}
