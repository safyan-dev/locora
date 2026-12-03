import { useMemo } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useAuth, Roles } from '@locora/auth'
import { OrderStatus, type Merchant, type OrderSummary, type Store } from '@locora/types'
import { useMerchantStores, useMyMerchant } from '@/features/merchants/hooks/useMerchants'
import { fetchOrders, fetchStoreOrders } from '../api/orders.api'

interface MerchantOrderFeed {
  merchant: Merchant | undefined
  stores: Store[]
  orders: OrderSummary[]
  pending: OrderSummary[]
  isLoading: boolean
  error: unknown
  refetch: () => void
}

/**
 * Orders across the signed-in merchant's stores. The dashboard and the header's
 * notifications menu share this so the queries and cache keys are one and the same.
 */
export function useMerchantOrderFeed(): MerchantOrderFeed {
  const { hasRole } = useAuth()
  const isMerchant = hasRole([Roles.Merchant, Roles.Admin])

  const mine = useMyMerchant()
  const stores = useMerchantStores(isMerchant ? (mine.data?.id ?? '') : '')

  const storeIds = useMemo(() => (stores.data ?? []).map((store) => store.id), [stores.data])

  // One query covers every store. A hook per store would make the hook count depend on data.
  const storeOrders = useQuery({
    queryKey: ['admin', 'orders', 'stores', storeIds.join(',')] as const,
    queryFn: async () => {
      const lists = await Promise.all(storeIds.map((storeId) => fetchStoreOrders(storeId, 1, 50)))
      return lists.flatMap((list) => list.items)
    },
    enabled: Boolean(mine.data?.id) && storeIds.length > 0,
  })

  const orders = useMemo(
    () =>
      [...(storeOrders.data ?? [])].sort(
        (a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime(),
      ),
    [storeOrders.data],
  )

  return {
    merchant: mine.data,
    stores: stores.data ?? [],
    orders,
    pending: orders.filter((order) => order.status === OrderStatus.Pending),
    isLoading: stores.isLoading || storeOrders.isLoading,
    error: mine.error ?? stores.error ?? storeOrders.error ?? null,
    refetch: () => {
      void stores.refetch()
      void storeOrders.refetch()
    },
  }
}

interface AdminOrderFeed {
  orders: OrderSummary[]
  pending: OrderSummary[]
  isLoading: boolean
  error: unknown
  refetch: () => void
}

/**
 * Platform-wide order feed for admins: one request for the latest 100 orders across every
 * store. The dashboard and the header's notifications menu share this query.
 */
export function useAdminOrderFeed(): AdminOrderFeed {
  const { hasRole } = useAuth()

  const allOrders = useQuery({
    queryKey: ['admin', 'orders', 'feed'] as const,
    queryFn: () => fetchOrders({ page: 1, pageSize: 100 }),
    enabled: hasRole([Roles.Admin]),
  })

  const orders = useMemo(
    () => allOrders.data?.items ?? [],
    [allOrders.data],
  )

  return {
    orders,
    pending: orders.filter((order) => order.status === OrderStatus.Pending),
    isLoading: allOrders.isLoading,
    error: allOrders.error ?? null,
    refetch: () => void allOrders.refetch(),
  }
}

interface AllOrdersPageResult {
  items: OrderSummary[]
  totalCount: number
  totalPages: number
  isLoading: boolean
  error: unknown
  refetch: () => void
}

/** Server-paged admin order list with optional status filter and order-number search. */
export function useAllOrdersPage(
  page: number,
  pageSize: number,
  status: OrderStatus | null,
  search: string,
): AllOrdersPageResult {
  const { hasRole } = useAuth()
  const term = search.trim()

  const result = useQuery({
    queryKey: ['admin', 'orders', 'list', page, pageSize, status, term] as const,
    queryFn: () => fetchOrders({ page, pageSize, status, search: term || undefined }),
    enabled: hasRole([Roles.Admin]),
    // Status/search/page flips keep the previous list visible instead of collapsing.
    placeholderData: keepPreviousData,
  })

  return {
    items: result.data?.items ?? [],
    totalCount: result.data?.totalCount ?? 0,
    totalPages: result.data?.totalPages ?? 1,
    isLoading: result.isLoading,
    error: result.error ?? null,
    refetch: () => void result.refetch(),
  }
}
