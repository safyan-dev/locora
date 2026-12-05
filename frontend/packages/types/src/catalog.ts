export interface Category {
  id: string
  storeId: string
  name: string
  description: string | null
  createdAt: string
}

export interface Product {
  id: string
  storeId: string
  categoryId: string
  name: string
  description: string
  price: number
  imageUrl: string | null
  isAvailable: boolean
  createdAt: string
  updatedAt: string
}

export interface CreateCategoryRequest {
  name: string
  description: string | null
}

export interface UpdateCategoryRequest extends CreateCategoryRequest {}

export interface CreateProductRequest {
  categoryId: string
  name: string
  description: string
  price: number
  imageUrl: string | null
}

export interface UpdateProductRequest {
  name: string
  description: string
  price: number
  imageUrl: string | null
}

export interface ProductSearchParams {
  storeId?: string
  categoryId?: string
  isAvailable?: boolean
  search?: string
  minPrice?: number
  maxPrice?: number
  sort?: string
  page?: number
  pageSize?: number
}
