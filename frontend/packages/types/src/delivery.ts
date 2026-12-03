import type { DeliveryStatus } from './enums'

export interface Courier {
  id: string
  userId: string
  name: string
  phoneNumber: string
  isAvailable: boolean
  createdAt: string
}

export interface DeliveryStatusHistory {
  id: string
  status: DeliveryStatus
  notes: string | null
  createdAt: string
}

export interface Delivery {
  id: string
  orderId: string
  courierId: string | null
  /** Surfaced so customers know who is bringing their order. */
  courierName: string | null
  courierPhoneNumber: string | null
  status: DeliveryStatus
  pickupAddress: string
  deliveryAddress: string
  createdAt: string
  updatedAt: string
  deliveredAt: string | null
  history: DeliveryStatusHistory[]
}

export interface RegisterCourierRequest {
  name: string
  phoneNumber: string
}

export interface UpdateCourierProfileRequest {
  name: string
  phoneNumber: string
}

export interface UpdateCourierAvailabilityRequest {
  isAvailable: boolean
}

export interface CreateDeliveryRequest {
  orderId: string
  pickupAddress: string
  deliveryAddress: string
}

export interface AssignCourierRequest {
  courierId: string
}

export interface MarkDeliveryFailedRequest {
  notes: string | null
}
