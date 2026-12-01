import axios, { type AxiosError } from 'axios'
import type { ApiError, ProblemDetails } from '../../types/api'
import { apiConfig } from './config'

export class ApiRequestError extends Error {
  readonly status: number
  readonly code: string
  readonly details?: Record<string, string[]>

  constructor(error: ApiError) {
    super(error.message)
    this.name = 'ApiRequestError'
    this.status = error.status
    this.code = error.code
    if (error.details) {
      this.details = error.details
    }
  }
}

export const apiClient = axios.create({
  baseURL: apiConfig.baseUrl,
  timeout: apiConfig.timeoutMs,
  headers: {
    Accept: 'application/json',
  },
})

apiClient.interceptors.request.use((config) => {
  config.headers.set(apiConfig.correlationIdHeader, crypto.randomUUID())
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ProblemDetails>) => {
    const problem = error.response?.data
    const status = error.response?.status ?? 0

    return Promise.reject(
      new ApiRequestError({
        status,
        code: problem?.code ?? problem?.title ?? 'network_error',
        message: problem?.detail ?? error.message,
        ...(problem?.errors ? { details: problem.errors } : {}),
      }),
    )
  },
)

export function isApiRequestError(value: unknown): value is ApiRequestError {
  return value instanceof ApiRequestError
}
