import type { DevTokenRequest, DevTokenResponse } from '@locora/types'
import { post } from '@/lib/http'

/** Development-only: the Identity service issues tokens here when running Development. */
export function requestDevToken(request: DevTokenRequest): Promise<DevTokenResponse> {
  return post<DevTokenResponse, DevTokenRequest>('/api/identity/dev/token', request)
}
