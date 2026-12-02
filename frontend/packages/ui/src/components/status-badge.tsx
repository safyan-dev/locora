import { Badge } from './badge'
import { DeliveryStatus, MerchantStatus, OrderStatus, deliveryStatusLabels, merchantStatusLabels, orderStatusLabels } from '@locora/types'

type Tone = 'default' | 'secondary' | 'outline' | 'success' | 'warning' | 'destructive'

const merchantTones: Record<MerchantStatus, Tone> = {
  [MerchantStatus.Pending]: 'warning',
  [MerchantStatus.Active]: 'success',
  [MerchantStatus.Suspended]: 'destructive',
}

const orderTones: Record<OrderStatus, Tone> = {
  [OrderStatus.Pending]: 'warning',
  [OrderStatus.Confirmed]: 'default',
  [OrderStatus.Rejected]: 'destructive',
  [OrderStatus.Preparing]: 'default',
  [OrderStatus.Ready]: 'success',
  [OrderStatus.Cancelled]: 'secondary',
}

const deliveryTones: Record<DeliveryStatus, Tone> = {
  [DeliveryStatus.Pending]: 'warning',
  [DeliveryStatus.Assigned]: 'default',
  [DeliveryStatus.PickedUp]: 'default',
  [DeliveryStatus.InTransit]: 'default',
  [DeliveryStatus.Delivered]: 'success',
  [DeliveryStatus.Failed]: 'destructive',
}

export function MerchantStatusBadge({ status }: { status: MerchantStatus }) {
  return <Badge variant={merchantTones[status]}>{merchantStatusLabels[status]}</Badge>
}

export function OrderStatusBadge({ status }: { status: OrderStatus }) {
  return <Badge variant={orderTones[status]}>{orderStatusLabels[status]}</Badge>
}

export function DeliveryStatusBadge({ status }: { status: DeliveryStatus }) {
  return <Badge variant={deliveryTones[status]}>{deliveryStatusLabels[status]}</Badge>
}

export function OpenStatusBadge({ isOpen }: { isOpen: boolean }) {
  return (
    <Badge variant={isOpen ? 'success' : 'secondary'}>{isOpen ? 'Open' : 'Closed'}</Badge>
  )
}

export function AvailabilityBadge({ isAvailable }: { isAvailable: boolean }) {
  return (
    <Badge variant={isAvailable ? 'success' : 'secondary'}>
      {isAvailable ? 'Available' : 'Unavailable'}
    </Badge>
  )
}
