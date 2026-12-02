import type { Category, PagedResult, Product, ProductSearchParams } from '@locora/types'
import { api } from '@/lib/api'
import { getOne, getPaged } from '@/lib/http'

export function fetchCategories(storeId: string) {
  return getOne<Category[]>(`/api/stores/${storeId}/categories`)
}

export function fetchStoreProducts(
  storeId: string,
  params: {
    page?: number
    pageSize?: number
    categoryId?: string
    isAvailable?: boolean
  } = {},
): Promise<PagedResult<Product>> {
  return api
    .get<PagedResult<Product>>(`/api/stores/${storeId}/products`, { params })
    .then((response) => response.data)
}

export function fetchProduct(productId: string) {
  return getOne<Product>(`/api/products/${productId}`)
}

export function searchProducts(params: ProductSearchParams) {
  return api
    .get<PagedResult<Product>>('/api/products/search', { params })
    .then((response) => response.data)
}

export { getPaged }
