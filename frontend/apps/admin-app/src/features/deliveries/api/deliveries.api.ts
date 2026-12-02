import type {
  AssignCourierRequest,
  Courier,
  Delivery,
  DeliveryStatusHistory,
  RegisterCourierRequest,
} from '@locora/types'
import { getOne, patch, post } from '@/lib/http'

export function registerCourier(request: RegisterCourierRequest) {
  return post<Courier, RegisterCourierRequest>('/api/couriers', request)
}

export function setCourierAvailability(isAvailable: boolean) {
  return patch<Courier, { isAvailable: boolean }>('/api/couriers/me/availability', {
    isAvailable,
  })
}

/** Only the signed-in courier's deliveries — there is no list-all endpoint. */
export function fetchMyDeliveries() {
  return getOne<Delivery[]>('/api/couriers/me/deliveries')
}

export function fetchDelivery(deliveryId: string) {
  return getOne<Delivery>(`/api/deliveries/${deliveryId}`)
}

export function fetchDeliveryHistory(deliveryId: string) {
  return getOne<DeliveryStatusHistory[]>(`/api/deliveries/${deliveryId}/history`)
}

export function assignCourier(deliveryId: string, request: AssignCourierRequest) {
  return post<Delivery, AssignCourierRequest>(`/api/deliveries/${deliveryId}/assign`, request)
}

export function markPickedUp(deliveryId: string) {
  return patch<Delivery>(`/api/deliveries/${deliveryId}/pickup`)
}

export function markInTransit(deliveryId: string) {
  return patch<Delivery>(`/api/deliveries/${deliveryId}/in-transit`)
}

export function markDelivered(deliveryId: string) {
  return patch<Delivery>(`/api/deliveries/${deliveryId}/delivered`)
}

export function markFailed(deliveryId: string, notes: string | null) {
  return patch<Delivery, { notes: string | null }>(`/api/deliveries/${deliveryId}/failed`, { notes })
}

export async function fetchDeliveryByOrder(orderId: string): Promise<Delivery | null> {
  try {
    return await getOne<Delivery>(`/api/orders/${orderId}/delivery`)
  } catch (error) {
    if (typeof error === 'object' && error !== null && 'status' in error && error.status === 404) {
      return null
    }

    throw error
  }
}
