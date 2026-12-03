import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@locora/auth'
import { DeliveryStatus } from '@locora/types'
import { fetchDeliveryByOrder } from '../api/delivery.api'

const ACTIVE_STATUSES: ReadonlySet<DeliveryStatus> = new Set([
  DeliveryStatus.Pending,
  DeliveryStatus.Assigned,
  DeliveryStatus.PickedUp,
  DeliveryStatus.InTransit,
])

const IDLE_POLL_MS = 3000
const ACTIVE_POLL_MS = 5000

export function useOrderDelivery(orderId: string) {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: ['delivery', 'by-order', orderId],
    queryFn: () => fetchDeliveryByOrder(orderId),
    enabled: Boolean(orderId) && isAuthenticated,
    // Live tracking: poll until the delivery exists (it is created asynchronously from
    // `order.placed`), then keep polling while it is on the move, and stop once it lands.
    refetchInterval: (query) => {
      const delivery = query.state.data

      if (!delivery) {
        return IDLE_POLL_MS
      }

      return ACTIVE_STATUSES.has(delivery.status) ? ACTIVE_POLL_MS : false
    },
    retry: false,
  })
}
