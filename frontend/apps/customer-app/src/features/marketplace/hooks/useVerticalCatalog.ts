import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import type { MerchantType, Product } from '@locora/types'
import { fetchCategories } from '@/features/catalog/api/catalog.api'
import { sellerKeys } from './useSellers'
import { fetchMerchantStores, fetchMerchants } from '@/features/merchants/api/merchants.api'
import { api } from '@/lib/api'
import type { PagedResult } from '@locora/types'

export interface VerticalSeller {
  storeId: string
  storeName: string
  merchantId: string
  merchantName: string
  categories: Record<string, string>
}

export interface VerticalCatalog {
  sellers: VerticalSeller[]
  /** Products from every seller in this vertical. */
  products: Product[]
  categoryNames: Map<string, string>
  isLoading: boolean
  error: unknown
  refetch: () => void
}

interface IndexRow {
  id: string
  merchantId: string
  name: string
}

/**
 * One cached index per vertical.
 *
 * A product carries a store id and a store carries its merchant, so answering "which products
 * belong to restaurants" means resolving the seller graph once. That is a bounded, cached set of
 * requests per vertical — never one request per product on screen, which the gateway rate limit
 * makes impossible.
 */
export function useVerticalCatalog(vertical: MerchantType) {
  const index = useQuery({
    queryKey: ['marketplace', 'vertical', vertical] as const,
    queryFn: async (): Promise<{ sellers: VerticalSeller[]; products: Product[] }> => {
      const merchants = await fetchMerchants({ page: 1, pageSize: 100 })
      const matching = merchants.items.filter((merchant) => merchant.merchantType === vertical)

      const storeLists = await Promise.all(matching.map((merchant) => fetchMerchantStores(merchant.id)))

      const flat: IndexRow[] = storeLists
        .flat()
        .map((store) => ({ id: store.id, merchantId: store.merchantId, name: store.name }))

      // Category labels and product rows for every seller is two requests per store, which is
      // too much on first paint. Products alone can come back in one call per store; category
      // names are fetched on the page that actually filters by them.
      const productLists = await Promise.all(
        flat.map((store) =>
          api
            .get<PagedResult<Product>>('/api/products/search', {
              params: { storeId: store.id, page: 1, pageSize: 40 },
            })
            .then((response) => response.data.items),
        ),
      )

      // Only the stores that actually returned products need their categories named.
      const stocked = flat.filter((_store, position) => (productLists[position]?.length ?? 0) > 0)

      const categoryLists = await Promise.all(stocked.map((store) => fetchCategories(store.id)))

      const byMerchant = new Map(matching.map((merchant) => [merchant.id, merchant]))
      const namesByStore = new Map(
        stocked.map((store, position) => [store.id, categoryLists[position] ?? []]),
      )

      const sellers: VerticalSeller[] = flat.map((store) => {
        const categories: Record<string, string> = {}

        for (const category of namesByStore.get(store.id) ?? []) {
          categories[category.id] = category.name
        }

        return {
          storeId: store.id,
          storeName: store.name,
          merchantId: store.merchantId,
          merchantName: byMerchant.get(store.merchantId)?.name ?? store.name,
          categories,
        }
      })

      return { sellers, products: productLists.flat() }
    },
    staleTime: 10 * 60_000,
  })

  const sellersById = useMemo(
    () => new Map((index.data?.sellers ?? []).map((seller) => [seller.storeId, seller])),
    [index.data?.sellers],
  )

  const categoryNames = useMemo(() => {
    const merged = new Map<string, string>()

    for (const seller of index.data?.sellers ?? []) {
      for (const [id, name] of Object.entries(seller.categories)) {
        merged.set(id, name)
      }
    }

    return merged
  }, [index.data?.sellers])

  return {
    sellers: index.data?.sellers ?? [],
    sellersById,
    products: index.data?.products ?? [],
    categoryNames,
    isLoading: index.isLoading,
    error: index.error,
    refetch: () => void index.refetch(),
  }
}

export { sellerKeys }
