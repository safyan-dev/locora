import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { merchantTypeLabels, type Merchant, type MerchantType, type Store } from '@locora/types'
import { fetchMerchantStores, fetchMerchants, fetchStore, fetchStores } from '@/features/merchants/api/merchants.api'

export const sellerKeys = {
  index: (page: number) => ['sellers', 'index', page] as const,
  stores: (merchantId: string) => ['sellers', 'stores', merchantId] as const,
  store: (storeId: string) => ['sellers', 'store', storeId] as const,
}

/** Enough merchants to cover every active seller in a development dataset. */
const INDEX_PAGE_SIZE = 100

/**
 * The merchant index: one request, no fan-out.
 *
 * Pages that need a store resolve it lazily for the handful of sellers they actually render.
 */
export function useSellerDirectory() {
  const merchants = useQuery({
    queryKey: sellerKeys.index(1),
    queryFn: () => fetchMerchants({ page: 1, pageSize: INDEX_PAGE_SIZE }),
    staleTime: 10 * 60_000,
  })

  const items = useMemo(() => merchants.data?.items ?? [], [merchants.data?.items])

  const merchantsById = useMemo(
    () => new Map(items.map((merchant) => [merchant.id, merchant])),
    [items],
  )

  return {
    merchants: items,
    merchantsById,
    isLoading: merchants.isLoading,
    error: merchants.error,
    refetch: merchants.refetch,
  }
}

/**
 * Every store on the platform, keyed by id for seller attribution.
 *
 * A product carries a store id, and a store carries its merchant, so one paged stores request
 * replaces the per-merchant store fan-out wherever only names are needed.
 */
export function useStoreDirectory() {
  const stores = useQuery({
    queryKey: ['sellers', 'stores-index'] as const,
    queryFn: () => fetchStores({ page: 1, pageSize: INDEX_PAGE_SIZE }),
    staleTime: 10 * 60_000,
  })

  const items = useMemo(() => stores.data?.items ?? [], [stores.data?.items])

  const storesById = useMemo(() => new Map(items.map((store) => [store.id, store])), [items])

  return {
    stores: items,
    storesById,
    isLoading: stores.isLoading,
    error: stores.error,
    refetch: stores.refetch,
  }
}

/**
 * Resolves the stores behind a set of products, deduped and cached.
 *
 * A product carries a store id, and a store carries its merchant. Fetching each distinct store
 * once per page is a handful of cached requests, unlike fanning out over every merchant.
 */
export function useStoresForProducts(storeIds: string[]) {
  const ids = useMemo(() => [...new Set(storeIds)].sort(), [storeIds])

  const stores = useQuery({
    queryKey: ['sellers', 'by-store', ids.join(',')] as const,
    queryFn: async () => {
      const rows = await Promise.all(
        ids.map((storeId) =>
          fetchStore(storeId).catch(() => null),
        ),
      )

      return rows.filter((store): store is Store => store !== null)
    },
    enabled: ids.length > 0,
    staleTime: 10 * 60_000,
  })

  return useMemo(() => new Map((stores.data ?? []).map((store) => [store.id, store])), [stores.data])
}

/**
 * The open store for a specific merchant. Used by a card that links straight into a menu, so only
 * the sellers on screen cost a request.
 */
export function useOpenStore(merchantId: string | undefined) {
  const stores = useQuery({
    queryKey: sellerKeys.stores(merchantId ?? ''),
    queryFn: () => fetchMerchantStores(merchantId!),
    enabled: Boolean(merchantId),
    staleTime: 10 * 60_000,
  })

  const list = stores.data ?? []

  return {
    store: list.find((store) => store.isOpen) ?? list[0],
    isLoading: stores.isLoading,
  }
}

/** Resolves a single store from an id that a product already carries. */
export function useSellerForStore(storeId: string | undefined) {
  const store = useQuery({
    queryKey: sellerKeys.store(storeId ?? ''),
    queryFn: () => fetchStore(storeId!),
    enabled: Boolean(storeId),
    staleTime: 10 * 60_000,
  })

  return {
    store: store.data,
    merchantId: store.data?.merchantId,
    isLoading: store.isLoading,
  }
}

export function sellerLabel(merchantType: MerchantType): string {
  return merchantTypeLabels[merchantType]
}

export type { Merchant, Store }
