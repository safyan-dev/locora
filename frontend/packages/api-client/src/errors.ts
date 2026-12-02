import type { ApiError } from '@locora/types'

export class ApiRequestError extends Error {
  readonly status: number
  readonly code: string
  readonly details: Record<string, string[]> | undefined

  constructor(error: ApiError) {
    super(error.message)
    this.name = 'ApiRequestError'
    this.status = error.status
    this.code = error.code
    this.details = error.details
  }

  get isUnauthorized(): boolean {
    return this.status === 401
  }

  get isForbidden(): boolean {
    return this.status === 403
  }

  get isNotFound(): boolean {
    return this.status === 404
  }

  get isValidation(): boolean {
    return this.status === 400 || this.status === 422
  }
}

export function isApiRequestError(value: unknown): value is ApiRequestError {
  return value instanceof ApiRequestError
}

export function errorMessage(value: unknown, fallback = 'Something went wrong.'): string {
  if (isApiRequestError(value)) {
    return value.message
  }

  if (value instanceof Error) {
    return value.message
  }

  return fallback
}
