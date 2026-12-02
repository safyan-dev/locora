import type { MerchantStatus, MerchantType } from './enums'

export interface Merchant {
  id: string
  ownerId: string
  name: string
  description: string
  merchantType: MerchantType
  email: string
  phoneNumber: string
  imageUrl: string | null
  status: MerchantStatus
  createdAt: string
  updatedAt: string
}

export interface Store {
  id: string
  merchantId: string
  name: string
  address: string
  latitude: number | null
  longitude: number | null
  isOpen: boolean
  openingTime: string | null
  closingTime: string | null
  createdAt: string
  updatedAt: string
}

export interface CreateMerchantRequest {
  name: string
  description: string
  merchantType: MerchantType
  email: string
  phoneNumber: string
  imageUrl?: string | null
}

export interface UpdateMerchantRequest extends CreateMerchantRequest {}

export interface CreateStoreRequest {
  name: string
  address: string
  latitude: number | null
  longitude: number | null
  openingTime: string | null
  closingTime: string | null
}

export interface UpdateStoreRequest extends CreateStoreRequest {}
