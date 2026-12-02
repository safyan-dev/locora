import { useQuery } from '@tanstack/react-query'
import { fetchMerchant, fetchMerchantStores, fetchMerchants, fetchStore } from '../api/merchants.api'

export const merchantKeys = {
  list: (page: number) => ['merchants', 'list', page] as const,
  detail: (merchantId: string) => ['merchants', 'detail', merchantId] as const,
  stores: (merchantId: string) => ['merchants', 'stores', merchantId] as const,
  store: (storeId: string) => ['stores', 'detail', storeId] as const,
}

export function useMerchants(page = 1, pageSize = 20) {
  return useQuery({
    queryKey: merchantKeys.list(page),
    queryFn: () => fetchMerchants({ page, pageSize }),
  })
}

export function useMerchant(merchantId: string) {
  return useQuery({
    queryKey: merchantKeys.detail(merchantId),
    queryFn: () => fetchMerchant(merchantId),
    enabled: Boolean(merchantId),
  })
}

export function useMerchantStores(merchantId: string) {
  return useQuery({
    queryKey: merchantKeys.stores(merchantId),
    queryFn: () => fetchMerchantStores(merchantId),
    enabled: Boolean(merchantId),
  })
}

export function useStore(storeId: string) {
  return useQuery({
    queryKey: merchantKeys.store(storeId),
    queryFn: () => fetchStore(storeId),
    enabled: Boolean(storeId),
  })
}
