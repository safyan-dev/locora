import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useAuth, Roles } from '@locora/auth'
import { OrderStatus, type Merchant, type OrderSummary, type Store } from '@locora/types'
import { useMerchantStores, useMyMerchant } from '@/features/merchants/hooks/useMerchants'
import { fetchStoreOrders } from '../api/orders.api'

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
