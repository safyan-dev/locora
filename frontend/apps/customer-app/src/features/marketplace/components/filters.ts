/**
 * The filter model shared by every product-browsing surface (vertical pages, search, store
 * catalog). Filters travel in the URL on discovery pages, so a filtered view is shareable and
 * back/forward-safe; `parseFilters`/`writeFilters` keep the mapping in one place.
 */
export type ProductSort = 'default' | 'price-asc' | 'price-desc' | 'name'

export interface ProductFilters {
  sort: ProductSort
  availableOnly: boolean
  minPrice: number | null
  maxPrice: number | null
  categoryId: string | null
}

export const defaultFilters: ProductFilters = {
  sort: 'default',
  availableOnly: false,
  minPrice: null,
  maxPrice: null,
  categoryId: null,
}

const SORTS: ProductSort[] = ['default', 'price-asc', 'price-desc', 'name']

function parseNumber(raw: string | null): number | null {
  if (raw === null || raw.trim() === '') {
    return null
  }

  const value = Number(raw)

  return Number.isFinite(value) && value >= 0 ? value : null
}

export function parseFilters(params: URLSearchParams): ProductFilters {
  const sort = params.get('sort') as ProductSort | null

  return {
    sort: sort && SORTS.includes(sort) ? sort : 'default',
    availableOnly: params.get('available') === '1',
    minPrice: parseNumber(params.get('min')),
    maxPrice: parseNumber(params.get('max')),
    categoryId: params.get('category'),
  }
}

/** Writes only the filter keys; query text and other params the page owns are left alone. */
export function writeFilters(params: URLSearchParams, filters: ProductFilters): void {
  if (filters.sort !== 'default') {
    params.set('sort', filters.sort)
  } else {
    params.delete('sort')
  }

  if (filters.availableOnly) {
    params.set('available', '1')
  } else {
    params.delete('available')
  }

  if (filters.minPrice !== null) {
    params.set('min', String(filters.minPrice))
  } else {
    params.delete('min')
  }

  if (filters.maxPrice !== null) {
    params.set('max', String(filters.maxPrice))
  } else {
    params.delete('max')
  }

  if (filters.categoryId !== null && filters.categoryId !== '') {
    params.set('category', filters.categoryId)
  } else {
    params.delete('category')
  }
}

export function filtersAreDefault(filters: ProductFilters): boolean {
  return (
    filters.sort === 'default' &&
    !filters.availableOnly &&
    filters.minPrice === null &&
    filters.maxPrice === null &&
    (filters.categoryId === null || filters.categoryId === '')
  )
}
