import { QueryClient } from '@tanstack/react-query'
import { ApiRequestError } from './errors'

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 30_000,
        refetchOnWindowFocus: false,
        retry: (failureCount, error) => {
          // Never retry a client error; only transient/network failures are worth a retry.
          if (error instanceof ApiRequestError && error.status >= 400 && error.status < 500) {
            return false
          }

          return failureCount < 1
        },
      },
      mutations: {
        retry: false,
      },
    },
  })
}
