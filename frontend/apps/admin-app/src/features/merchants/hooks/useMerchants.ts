import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type {
  CreateMerchantRequest,
  CreateStoreRequest,
  UpdateMerchantRequest,
  UpdateStoreRequest,
} from '@locora/types'
import {
  changeStoreStatus,
  createMerchant,
  createStore,
  fetchMerchant,
  fetchMerchantStores,
  fetchMerchants,
  fetchMyMerchant,
  fetchStore,
  updateMerchant,
  updateStore,
} from '../api/merchants.api'

export const merchantKeys = {
  list: (page: number) => ['admin', 'merchants', 'list', page] as const,
  mine: ['admin', 'merchants', 'mine'] as const,
  detail: (merchantId: string) => ['admin', 'merchants', 'detail', merchantId] as const,
  stores: (merchantId: string) => ['admin', 'merchants', 'stores', merchantId] as const,
  store: (storeId: string) => ['admin', 'stores', 'detail', storeId] as const,
}

export function useMerchants(page = 1, pageSize = 20) {
  return useQuery({
    queryKey: merchantKeys.list(page),
    queryFn: () => fetchMerchants({ page, pageSize }),
  })
}

export function useMyMerchant() {
  return useQuery({
    queryKey: merchantKeys.mine,
    queryFn: fetchMyMerchant,
    retry: false,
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

export function useCreateMerchant() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: CreateMerchantRequest) => createMerchant(request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['admin', 'merchants'] })
    },
  })
}

export function useUpdateMerchant(merchantId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: UpdateMerchantRequest) => updateMerchant(merchantId, request),
    onSuccess: (merchant) => {
      queryClient.setQueryData(merchantKeys.detail(merchantId), merchant)
      void queryClient.invalidateQueries({ queryKey: ['admin', 'merchants'] })
    },
  })
}

export function useCreateStore(merchantId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: CreateStoreRequest) => createStore(merchantId, request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: merchantKeys.stores(merchantId) })
    },
  })
}

export function useUpdateStore(storeId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: UpdateStoreRequest) => updateStore(storeId, request),
    onSuccess: (store) => queryClient.setQueryData(merchantKeys.store(storeId), store),
  })
}

export function useChangeStoreStatus(storeId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (isOpen: boolean) => changeStoreStatus(storeId, isOpen),
    onSuccess: (store) => {
      queryClient.setQueryData(merchantKeys.store(storeId), store)
      void queryClient.invalidateQueries({ queryKey: ['admin', 'merchants', 'stores'] })
    },
  })
}
