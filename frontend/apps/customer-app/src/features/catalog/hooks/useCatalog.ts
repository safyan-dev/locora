import { useQuery } from '@tanstack/react-query'
import { fetchCategories, fetchProduct, fetchStoreProducts } from '../api/catalog.api'

export const catalogKeys = {
  categories: (storeId: string) => ['catalog', 'categories', storeId] as const,
  products: (
    storeId: string,
    page: number,
    categoryId?: string,
    isAvailable?: boolean,
  ) =>
    ['catalog', 'products', storeId, page, categoryId ?? 'all', isAvailable ?? 'any'] as const,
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
  } = {},
) {
  return useQuery({
    queryKey: catalogKeys.products(storeId, params.page ?? 1, params.categoryId, params.isAvailable),
    queryFn: () => fetchStoreProducts(storeId, params),
    enabled: Boolean(storeId),
  })
}

export function useProduct(productId: string) {
  return useQuery({
    queryKey: catalogKeys.product(productId),
    queryFn: () => fetchProduct(productId),
    enabled: Boolean(productId),
  })
}
