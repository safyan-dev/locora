/** Mirrors the backend's paged response exactly. */
export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

/** RFC 9457 payload returned by every service. */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  traceId?: string
  code?: string
  errors?: Record<string, string[]>
}

export interface ApiError {
  status: number
  code: string
  message: string
  details?: Record<string, string[]>
}
