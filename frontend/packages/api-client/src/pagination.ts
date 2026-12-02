import type { PagedResult } from '@locora/types'

/** Build query params, dropping empty values so URLs stay clean. */
export function toQueryParams(input: Record<string, unknown>): Record<string, string | number | boolean> {
  const result: Record<string, string | number | boolean> = {}

  for (const [key, value] of Object.entries(input)) {
    if (value === undefined || value === null || value === '') {
      continue
    }

    result[key] = value as string | number | boolean
  }

  return result
}

export function emptyPage<T>(pageSize = 20): PagedResult<T> {
  return { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 }
}
