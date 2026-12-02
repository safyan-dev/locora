import type { Order, OrderSummary, PagedResult } from '@locora/types'
import { api } from '@/lib/api'
import { patch } from '@/lib/http'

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
