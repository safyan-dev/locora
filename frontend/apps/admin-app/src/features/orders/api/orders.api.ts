import type { Order, OrderStatus, OrderSummary, PagedResult } from '@locora/types'
import { api } from '@/lib/api'
import { patch } from '@/lib/http'

/** Platform-wide order list. Admin only — the API rejects every other role. */
export async function fetchOrders(
  params: {
    page?: number | undefined
    pageSize?: number | undefined
    status?: OrderStatus | null | undefined
    search?: string | undefined
  } = {},
): Promise<PagedResult<OrderSummary>> {
  const response = await api.get<PagedResult<OrderSummary>>('/api/orders', {
    params: {
      page: params.page ?? 1,
      pageSize: params.pageSize ?? 20,
      ...(params.status ? { status: params.status } : {}),
      ...(params.search ? { search: params.search } : {}),
    },
  })

  return response.data
}

export async function fetchStoreOrders(
  storeId: string,
  page = 1,
  pageSize = 20,
): Promise<PagedResult<OrderSummary>> {
  const response = await api.get<PagedResult<OrderSummary>>(`/api/stores/${storeId}/orders`, {
    params: { page, pageSize },
  })

  return response.data
}

export async function fetchOrder(orderId: string): Promise<Order> {
  const response = await api.get<Order>(`/api/orders/${orderId}`)
  return response.data
}

export function confirmOrder(orderId: string) {
  return patch<Order>(`/api/orders/${orderId}/confirm`)
}

export function rejectOrder(orderId: string) {
  return patch<Order>(`/api/orders/${orderId}/reject`)
}

export function markOrderPreparing(orderId: string) {
  return patch<Order>(`/api/orders/${orderId}/preparing`)
}

export function markOrderReady(orderId: string) {
  return patch<Order>(`/api/orders/${orderId}/ready`)
}
