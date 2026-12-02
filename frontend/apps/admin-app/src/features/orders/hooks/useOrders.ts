import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { OrderStatus } from '@locora/types'
import {
  confirmOrder,
  fetchOrder,
  fetchStoreOrders,
  markOrderPreparing,
  markOrderReady,
  rejectOrder,
} from '../api/orders.api'

export const adminOrderKeys = {
  store: (storeId: string, page: number) => ['admin', 'orders', 'store', storeId, page] as const,
  detail: (orderId: string) => ['admin', 'orders', 'detail', orderId] as const,
}

export function useStoreOrders(storeId: string, page = 1, pageSize = 20) {
  return useQuery({
    queryKey: adminOrderKeys.store(storeId, page),
    queryFn: () => fetchStoreOrders(storeId, page, pageSize),
    enabled: Boolean(storeId),
  })
}

export function useAdminOrder(orderId: string) {
  return useQuery({
    queryKey: adminOrderKeys.detail(orderId),
    queryFn: () => fetchOrder(orderId),
    enabled: Boolean(orderId),
  })
}

export function useOrderTransitions(orderId: string) {
  const queryClient = useQueryClient()

  const onSuccess = () => {
    void queryClient.invalidateQueries({ queryKey: ['admin', 'orders'] })
    void queryClient.invalidateQueries({ queryKey: adminOrderKeys.detail(orderId) })
  }

  return {
    confirm: useMutation({
      mutationFn: () => confirmOrder(orderId),
      onSuccess,
    }),
    reject: useMutation({
      mutationFn: () => rejectOrder(orderId),
      onSuccess,
    }),
    preparing: useMutation({
      mutationFn: () => markOrderPreparing(orderId),
      onSuccess,
    }),
    ready: useMutation({
      mutationFn: () => markOrderReady(orderId),
      onSuccess,
    }),
  }
}

/** Which actions the current status allows. Mirrors the backend state machine. */
export function availableActions(status: OrderStatus) {
  return {
    confirm: status === OrderStatus.Pending,
    reject: status === OrderStatus.Pending,
    preparing: status === OrderStatus.Confirmed,
    ready: status === OrderStatus.Preparing,
  }
}
