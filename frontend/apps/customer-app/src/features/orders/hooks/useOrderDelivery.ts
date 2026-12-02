import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@locora/auth'
import { fetchDeliveryByOrder } from '../api/delivery.api'

export function useOrderDelivery(orderId: string) {
  const { isAuthenticated } = useAuth()

  return useQuery({
    queryKey: ['delivery', 'by-order', orderId],
    queryFn: () => fetchDeliveryByOrder(orderId),
    enabled: Boolean(orderId) && isAuthenticated,
    // The delivery is created asynchronously from `order.placed`, so a just-placed
    // order legitimately has none for a moment. Poll briefly until it appears.
    refetchInterval: (query) => (query.state.data ? false : 3000),
    retry: false,
  })
}
