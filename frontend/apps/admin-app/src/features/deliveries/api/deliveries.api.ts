import type {
  AssignCourierRequest,
  Courier,
  Delivery,
  DeliveryStatusHistory,
  PagedResult,
  RegisterCourierRequest,
  UpdateCourierProfileRequest,
} from '@locora/types'
import { getOne, patch, post, put } from '@/lib/http'

export function registerCourier(request: RegisterCourierRequest) {
  return post<Courier, RegisterCourierRequest>('/api/couriers', request)
}

/** Every registered courier — dispatch uses this to fill the assign dropdown. Admin only. */
export function fetchCouriers() {
  return getOne<Courier[]>('/api/couriers')
}

/** The signed-in courier's profile, or null when this account is not a courier yet. */
export async function fetchMyCourier(): Promise<Courier | null> {
  try {
    return await getOne<Courier>('/api/couriers/me')
  } catch (error) {
    // 404: no profile yet. 403: the policy rejects non-courier identities — for those the
    // absence of a profile is the same signal.
    if (
      typeof error === 'object' &&
      error !== null &&
      'status' in error &&
      (error.status === 404 || error.status === 403)
    ) {
      return null
    }

    throw error
  }
}

export function updateCourierProfile(request: UpdateCourierProfileRequest) {
  return put<Courier, UpdateCourierProfileRequest>('/api/couriers/me', request)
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

/** Every delivery on the platform, newest first. Admin only. */
export function fetchDeliveries(page = 1, pageSize = 20, status?: number) {
  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

  if (status !== undefined) {
    query.set('status', String(status))
  }

  return getOne<PagedResult<Delivery>>(`/api/deliveries?${query.toString()}`)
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
