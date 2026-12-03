import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type {
  CreateCategoryRequest,
  CreateProductRequest,
  UpdateCategoryRequest,
  UpdateProductRequest,
} from '@locora/types'
import {
  changeProductAvailability,
  createCategory,
  createProduct,
  deleteCategory,
  deleteProduct,
  fetchCategories,
  fetchStoreProducts,
  updateCategory,
  updateProduct,
} from '../api/catalog.api'

export const catalogKeys = {
  categories: (storeId: string) => ['admin', 'catalog', 'categories', storeId] as const,
  products: (storeId: string, page: number, categoryId?: string) =>
    ['admin', 'catalog', 'products', storeId, page, categoryId ?? 'all'] as const,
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
  params: { page?: number; categoryId?: string } = {},
) {
  return useQuery({
    queryKey: catalogKeys.products(storeId, params.page ?? 1, params.categoryId),
    queryFn: () => fetchStoreProducts(storeId, params),
    enabled: Boolean(storeId),
    placeholderData: keepPreviousData,
  })
}

export function useCatalogMutations(storeId: string) {
  const queryClient = useQueryClient()

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: ['admin', 'catalog'] })
  }

  const createCategoryMutation = useMutation({
    mutationFn: (request: CreateCategoryRequest) => createCategory(storeId, request),
    onSuccess: invalidate,
  })

  const updateCategoryMutation = useMutation({
    mutationFn: ({ id, request }: { id: string; request: UpdateCategoryRequest }) =>
      updateCategory(id, request),
    onSuccess: invalidate,
  })

  const deleteCategoryMutation = useMutation({
    mutationFn: (id: string) => deleteCategory(id),
    onSuccess: invalidate,
  })

  const createProductMutation = useMutation({
    mutationFn: (request: CreateProductRequest) => createProduct(storeId, request),
    onSuccess: invalidate,
  })

  const updateProductMutation = useMutation({
    mutationFn: ({ id, request }: { id: string; request: UpdateProductRequest }) =>
      updateProduct(id, request),
    onSuccess: invalidate,
  })

  const availabilityMutation = useMutation({
    mutationFn: ({ id, isAvailable }: { id: string; isAvailable: boolean }) =>
      changeProductAvailability(id, isAvailable),
    onSuccess: invalidate,
  })

  const deleteProductMutation = useMutation({
    mutationFn: (id: string) => deleteProduct(id),
    onSuccess: invalidate,
  })

  return {
    createCategory: createCategoryMutation,
    updateCategory: updateCategoryMutation,
    deleteCategory: deleteCategoryMutation,
    createProduct: createProductMutation,
    updateProduct: updateProductMutation,
    changeAvailability: availabilityMutation,
    deleteProduct: deleteProductMutation,
  }
}
