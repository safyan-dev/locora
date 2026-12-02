import type { Delivery } from '@locora/types'
import { api } from '@/lib/api'

/** Track a delivery without failing the page when none exists yet. */
export async function fetchDeliveryByOrder(orderId: string): Promise<Delivery | null> {
  try {
    const response = await api.get<Delivery>(`/api/orders/${orderId}/delivery`)
    return response.data
  } catch (error) {
    if (typeof error === 'object' && error !== null && 'status' in error && error.status === 404) {
      return null
    }

    throw error
  }
}
