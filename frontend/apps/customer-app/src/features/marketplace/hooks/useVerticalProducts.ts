import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { searchProducts } from '@/features/catalog/api/catalog.api'
import { useSellerDirectory, useStoreDirectory } from './useSellers'
import type { Product } from '@locora/types'
import { useVerticalCatalog } from './useVerticalCatalog'
import type { MerchantType } from '@locora/types'

export type SortOrder = 'default' | 'price-asc' | 'price-desc' | 'name'

export interface VerticalProduct extends Product {
  sellerName: string
  storeName: string
}

/**
 * Products for a vertical, with seller attribution.
 *
 * Reads one cached catalogue per vertical rather than querying per product, then filters and
 * sorts in memory — the whole vertical is already on the client, so a filter change never
 * costs a round trip.
 */
export function useVerticalProducts(options: {
  vertical: MerchantType
  search?: string
  sort?: SortOrder
  categoryId?: string | null
  availableOnly?: boolean
  minPrice?: number | null
  maxPrice?: number | null
}) {
  const {
    vertical,
    search = '',
    sort = 'default',
    categoryId = null,
    availableOnly = false,
    minPrice = null,
    maxPrice = null,
  } = options
  const catalog = useVerticalCatalog(vertical)

  const products: VerticalProduct[] = useMemo(() => {
    const term = search.trim().toLowerCase()

    const rows = catalog.products
      .map((product) => {
        const seller = catalog.sellersById.get(product.storeId)

        return {
          ...product,
          sellerName: seller?.merchantName ?? '',
          storeName: seller?.storeName ?? '',
        }
      })
      .filter((product) => (categoryId ? product.categoryId === categoryId : true))
      .filter((product) => (term ? product.name.toLowerCase().includes(term) : true))
      .filter((product) => (availableOnly ? product.isAvailable : true))
      .filter((product) => (minPrice !== null ? product.price >= minPrice : true))
      .filter((product) => (maxPrice !== null ? product.price <= maxPrice : true))

    switch (sort) {
      case 'price-asc':
        return [...rows].sort((a, b) => a.price - b.price)
      case 'price-desc':
        return [...rows].sort((a, b) => b.price - a.price)
      case 'name':
        return [...rows].sort((a, b) => a.name.localeCompare(b.name))
      default:
        return rows
    }
  }, [
    catalog.products,
    catalog.sellersById,
    categoryId,
    search,
    sort,
    availableOnly,
    minPrice,
    maxPrice,
  ])

  const categoryNames = catalog.categoryNames

  const categories = useMemo(() => {
    const seen = new Map<string, string>()

    for (const product of catalog.products) {
      const name = categoryNames.get(product.categoryId)

      if (name && !seen.has(name)) {
        seen.set(name, product.categoryId)
      }
    }

    return [...seen.entries()]
      .map(([name, id]) => ({ id, name }))
      .sort((a, b) => a.name.localeCompare(b.name))
  }, [catalog.products, categoryNames])

  return {
    products,
    categories,
    isLoading: catalog.isLoading,
    error: catalog.error,
    refetch: catalog.refetch,
  }
}
/**
 * Every product on the platform, for the global search page.
 *
 * One request to the product search endpoint, with the page's filters applied server-side;
 * seller attribution comes from the stores index (a product carries a store id, a store carries
 * its merchant), both already cached by the time a shopper reaches search.
 */
export function useMarketplaceSearch(
  search: string,
  page = 1,
  filters: {
    categoryId?: string
    sort?: string
    availableOnly?: boolean
    minPrice?: number | null
    maxPrice?: number | null
  } = {},
) {
  const { categoryId, sort, availableOnly, minPrice, maxPrice } = filters
  const directory = useSellerDirectory()
  const storeDirectory = useStoreDirectory()

  const results = useQuery({
    queryKey: [
      'marketplace',
      'search',
      search,
      page,
      categoryId ?? null,
      sort ?? 'default',
      availableOnly ?? false,
      minPrice ?? null,
      maxPrice ?? null,
    ] as const,
    queryFn: () =>
      searchProducts({
        search: search.trim(),
        page,
        pageSize: 40,
        ...(categoryId ? { categoryId } : {}),
        ...(sort && sort !== 'default' ? { sort } : {}),
        ...(availableOnly ? { isAvailable: true } : {}),
        ...(minPrice !== null && minPrice !== undefined ? { minPrice } : {}),
        ...(maxPrice !== null && maxPrice !== undefined ? { maxPrice } : {}),
      }),
    enabled: search.trim().length > 0 || Boolean(categoryId),
    staleTime: 30_000,
  })

  const sellerByStoreId = useMemo(() => {
    const map = new Map<string, { sellerName: string; storeName: string }>()

    for (const store of storeDirectory.stores) {
      map.set(store.id, {
        sellerName: directory.merchantsById.get(store.merchantId)?.name ?? store.name,
        storeName: store.name,
      })
    }

    return map
  }, [storeDirectory.stores, directory.merchantsById])

  const products: VerticalProduct[] = useMemo(() => {
    const items = results.data?.items ?? []

    return items.map((product) => ({
      ...product,
      sellerName: sellerByStoreId.get(product.storeId)?.sellerName ?? '',
      storeName: sellerByStoreId.get(product.storeId)?.storeName ?? '',
    }))
  }, [results.data?.items, sellerByStoreId])

  return {
    products,
    totalCount: results.data?.totalCount ?? 0,
    isLoading: results.isLoading || storeDirectory.isLoading,
    error: results.error ?? storeDirectory.error,
    refetch: () => {
      void results.refetch()
      void storeDirectory.refetch()
    },
  }
}
