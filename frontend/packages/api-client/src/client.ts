import axios, { type AxiosError, type InternalAxiosRequestConfig } from 'axios'
import type { ProblemDetails } from '@locora/types'
import { ApiRequestError } from './errors'
import { toPascalCaseKeys } from './serialization'

export interface ApiClientOptions {
  baseUrl: string
  timeoutMs?: number
  correlationIdHeader?: string
  getAccessToken: () => string | null
  onUnauthorized?: () => void
}

const defaultCorrelationHeader = 'X-Correlation-Id'

export function createApiClient(options: ApiClientOptions) {
  const client = axios.create({
    baseURL: options.baseUrl,
    timeout: options.timeoutMs ?? 15_000,
    headers: { Accept: 'application/json' },
  })

  client.interceptors.request.use((config: InternalAxiosRequestConfig) => {
    config.headers.set(options.correlationIdHeader ?? defaultCorrelationHeader, crypto.randomUUID())

    const token = options.getAccessToken()

    if (token) {
      config.headers.set('Authorization', `Bearer ${token}`)
    }

    // Requests must be PascalCase; responses come back camelCase.
    if (config.data !== undefined && config.data !== null && typeof config.data === 'object') {
      config.data = toPascalCaseKeys(config.data)
    }

    return config
  })

  client.interceptors.response.use(
    (response) => response,
    (error: AxiosError<ProblemDetails>) => {
      const problem = error.response?.data
      const status = error.response?.status ?? 0

      if (status === 401) {
        options.onUnauthorized?.()
      }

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

  return client
}

export type ApiClient = ReturnType<typeof createApiClient>
