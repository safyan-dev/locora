import { createApiClient } from '@locora/api-client'
import { clearSession, readToken } from '@locora/auth'

/**
 * Single gateway client for the customer app. baseUrl is empty so requests go to the
 * same origin and the Vite dev proxy (or a real reverse proxy) forwards them.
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
