import { useEffect, useState } from 'react'
import { apiClient } from '../services/api/apiClient'
import { endpoints } from '../services/api/endpoints'

export type HealthState =
  | { status: 'loading' }
  | { status: 'ok' }
  | { status: 'error'; message: string }

export function useApiHealth(): HealthState {
  const [state, setState] = useState<HealthState>({ status: 'loading' })

  useEffect(() => {
    const controller = new AbortController()

    apiClient
      .get<string>(endpoints.gatewayHealth, { signal: controller.signal })
      .then(() => setState({ status: 'ok' }))
      .catch((error: unknown) => {
        if (controller.signal.aborted) {
          return
        }
        const message = error instanceof Error ? error.message : 'Gateway unreachable'
        setState({ status: 'error', message })
      })

    return () => controller.abort()
  }, [])

  return state
}
