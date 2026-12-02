import type {
  Category,
  CreateCategoryRequest,
  CreateProductRequest,
  PagedResult,
  Product,
  UpdateCategoryRequest,
  UpdateProductRequest,
} from '@locora/types'
import { api } from '@/lib/api'
import { getOne, post, put, remove } from '@/lib/http'

export function fetchCategories(storeId: string) {
  return getOne<Category[]>(`/api/stores/${storeId}/categories`)
}

export function createCategory(storeId: string, request: CreateCategoryRequest) {
  return post<Category, CreateCategoryRequest>(`/api/stores/${storeId}/categories`, request)
}

export function updateCategory(categoryId: string, request: UpdateCategoryRequest) {
  return put<Category, UpdateCategoryRequest>(`/api/categories/${categoryId}`, request)
}

export function deleteCategory(categoryId: string) {
  return remove<unknown>(`/api/categories/${categoryId}`)
}

export function fetchStoreProducts(
  storeId: string,
  params: {
    page?: number
    pageSize?: number
    categoryId?: string
    isAvailable?: boolean
  } = {},
) {
  return api
    .get<PagedResult<Product>>(`/api/stores/${storeId}/products`, { params })
    .then((response) => response.data)
}

export function fetchProduct(productId: string) {
  return getOne<Product>(`/api/products/${productId}`)
}

export function createProduct(storeId: string, request: CreateProductRequest) {
  return post<Product, CreateProductRequest>(`/api/stores/${storeId}/products`, request)
}

export function updateProduct(productId: string, request: UpdateProductRequest) {
  return put<Product, UpdateProductRequest>(`/api/products/${productId}`, request)
}

export function changeProductAvailability(productId: string, isAvailable: boolean) {
  return api
    .patch<Product>(`/api/products/${productId}/availability`, { isAvailable })
    .then((response) => response.data)
}

export function deleteProduct(productId: string) {
  return remove<unknown>(`/api/products/${productId}`)
}
