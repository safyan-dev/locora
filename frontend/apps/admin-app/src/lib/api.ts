import { createApiClient } from '@locora/api-client'
import { clearSession, readToken } from '@locora/auth'

/**
 * Admin talks to the same gateway. baseUrl is empty so requests stay same-origin and the
 * dev proxy (or a deployed reverse proxy) forwards them.
 */
export const api = createApiClient({
  baseUrl: String(import.meta.env.VITE_API_BASE_URL ?? ''),
  getAccessToken: readToken,
  onUnauthorized: () => {
    clearSession()

    if (window.location.pathname !== '/login') {
      window.location.assign('/login')
    }
  },
})
