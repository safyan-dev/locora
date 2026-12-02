import type { Merchant, Store } from '@locora/types'
import { getOne, getPaged } from '@/lib/http'

export function fetchMerchants(params: { page?: number; pageSize?: number } = {}) {
  return getPaged<Merchant>('/api/merchants', params)
}

export function fetchMerchant(merchantId: string) {
  return getOne<Merchant>(`/api/merchants/${merchantId}`)
}

export function fetchMerchantStores(merchantId: string) {
  return getOne<Store[]>(`/api/merchants/${merchantId}/stores`)
}

export function fetchStore(storeId: string) {
  return getOne<Store>(`/api/stores/${storeId}`)
}

export function fetchStores(params: { page?: number; pageSize?: number } = {}) {
  return getPaged<Store>('/api/stores', params)
}
