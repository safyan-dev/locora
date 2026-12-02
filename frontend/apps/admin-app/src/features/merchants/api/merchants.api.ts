import type {
  CreateMerchantRequest,
  CreateStoreRequest,
  Merchant,
  Store,
  UpdateMerchantRequest,
  UpdateStoreRequest,
} from '@locora/types'
import { getOne, getPaged, patch, post, put } from '@/lib/http'

export function fetchMerchants(params: { page?: number; pageSize?: number } = {}) {
  return getPaged<Merchant>('/api/merchants', params)
}

export function fetchMyMerchant() {
  return getOne<Merchant>('/api/merchants/me')
}

export function fetchMerchant(merchantId: string) {
  return getOne<Merchant>(`/api/merchants/${merchantId}`)
}

export function createMerchant(request: CreateMerchantRequest) {
  return post<Merchant, CreateMerchantRequest>('/api/merchants', request)
}

export function updateMerchant(merchantId: string, request: UpdateMerchantRequest) {
  return put<Merchant, UpdateMerchantRequest>(`/api/merchants/${merchantId}`, request)
}

export function fetchMerchantStores(merchantId: string) {
  return getOne<Store[]>(`/api/merchants/${merchantId}/stores`)
}

export function createStore(merchantId: string, request: CreateStoreRequest) {
  return post<Store, CreateStoreRequest>(`/api/merchants/${merchantId}/stores`, request)
}

export function fetchStore(storeId: string) {
  return getOne<Store>(`/api/stores/${storeId}`)
}

export function updateStore(storeId: string, request: UpdateStoreRequest) {
  return put<Store, UpdateStoreRequest>(`/api/stores/${storeId}`, request)
}

export function changeStoreStatus(storeId: string, isOpen: boolean) {
  return patch<Store, { isOpen: boolean }>(`/api/stores/${storeId}/status`, { isOpen })
}
