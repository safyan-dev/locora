import { useMemo } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import {
  fetchCategories,
  fetchProduct,
  fetchStoreProducts,
  searchProducts,
} from '../api/catalog.api'

export const catalogKeys = {
  categories: (storeId: string) => ['catalog', 'categories', storeId] as const,
  products: (
    storeId: string,
    page: number,
    categoryId?: string,
    isAvailable?: boolean,
    sort?: string,
    minPrice?: number | null,
    maxPrice?: number | null,
  ) =>
    [
      'catalog',
      'products',
      storeId,
      page,
      categoryId ?? 'all',
      isAvailable ?? 'any',
      sort ?? 'default',
      minPrice ?? null,
      maxPrice ?? null,
    ] as const,
  search: (storeId: string | undefined, search: string, page: number) =>
    ['catalog', 'search', storeId ?? 'all', search, page] as const,
  product: (productId: string) => ['catalog', 'product', productId] as const,
}

export function useCategories(storeId: string) {
  return useQuery({
    queryKey: catalogKeys.categories(storeId),
    queryFn: () => fetchCategories(storeId),
    enabled: Boolean(storeId),
  })
}

export function useStoreProducts(
  storeId: string,
  params: {
    page?: number
    pageSize?: number
    categoryId?: string
    isAvailable?: boolean
    sort?: string
    minPrice?: number | null
    maxPrice?: number | null
  } = {},
) {
  return useQuery({
    queryKey: catalogKeys.products(
      storeId,
      params.page ?? 1,
      params.categoryId,
      params.isAvailable,
      params.sort,
      params.minPrice ?? null,
      params.maxPrice ?? null,
    ),
    queryFn: () => fetchStoreProducts(storeId, params),
    enabled: Boolean(storeId),
    // Keep the previous page/filter on screen while the next one loads, so grids never
    // collapse into skeletons between page flips.
    placeholderData: keepPreviousData,
  })
}

/** Global product search; pass a storeId to scope it to one store. */
export function useProductSearch(
  storeId: string | undefined,
  search: string,
  page = 1,
  filters: {
    sort?: string
    isAvailable?: boolean
    minPrice?: number | null
    maxPrice?: number | null
  } = {},
) {
  return useQuery({
    queryKey: [
      'catalog',
      'search',
      storeId ?? 'all',
      search,
      page,
      filters.sort ?? 'default',
      filters.isAvailable ?? 'any',
      filters.minPrice ?? null,
      filters.maxPrice ?? null,
    ] as const,
    queryFn: () =>
      searchProducts({
        ...(storeId ? { storeId } : {}),
        search,
        page,
        ...(filters.sort && filters.sort !== 'default' ? { sort: filters.sort } : {}),
        ...(filters.isAvailable ? { isAvailable: true } : {}),
        ...(filters.minPrice !== null && filters.minPrice !== undefined
          ? { minPrice: filters.minPrice }
          : {}),
        ...(filters.maxPrice !== null && filters.maxPrice !== undefined
          ? { maxPrice: filters.maxPrice }
          : {}),
      }),
    enabled: search.trim().length > 0,
    placeholderData: keepPreviousData,
  })
}

/**
 * Category names for a set of stores, used to label marketplace filters.
 *
 * One query covers the whole set rather than a hook per store, so the hook count stays fixed
 * while stores arrive incrementally.
 */
export function useCategoryNames(storeIds: string[]) {
  const ids = useMemo(() => [...new Set(storeIds)].sort(), [storeIds])

  const names = useQuery({
    queryKey: ['catalog', 'category-names', ids.join(',')] as const,
    queryFn: async () => {
      const lists = await Promise.all(ids.map((storeId) => fetchCategories(storeId)))
      const merged: Record<string, string> = {}

      for (const list of lists) {
        for (const category of list) {
          merged[category.id] = category.name
        }
      }

      return merged
    },
    enabled: ids.length > 0,
    staleTime: 10 * 60_000,
  })

  return useMemo(() => new Map(Object.entries(names.data ?? {})), [names.data])
}

export function useProduct(productId: string) {
  return useQuery({
    queryKey: catalogKeys.product(productId),
    queryFn: () => fetchProduct(productId),
    enabled: Boolean(productId),
  })
}
