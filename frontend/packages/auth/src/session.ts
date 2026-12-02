import type { SessionClaims } from '@locora/types'

const TOKEN_KEY = 'locora.session.token'

/** The UI only reads claims; the services verify the token on every request. */
export function decodeToken(token: string): SessionClaims | null {
  const payload = token.split('.')[1]

  if (!payload) {
    return null
  }

  try {
    const normalized = payload.replace(/-/g, '+').replace(/_/g, '/')
    const padded = normalized.padEnd(normalized.length + ((4 - (normalized.length % 4)) % 4), '=')
    const decoded = JSON.parse(atob(padded)) as Record<string, unknown>

    const roles = decoded['role']
    const role = Array.isArray(roles) ? roles.map(String) : roles ? [String(roles)] : []

    return {
      sub: String(decoded['sub'] ?? ''),
      role,
      exp: Number(decoded['exp'] ?? 0),
    }
  } catch {
    return null
  }
}

export interface Session {
  token: string
  claims: SessionClaims
}

export function readSession(): Session | null {
  const token = localStorage.getItem(TOKEN_KEY)

  if (!token) {
    return null
  }

  const claims = decodeToken(token)

  if (!claims || claims.exp * 1000 <= Date.now()) {
    localStorage.removeItem(TOKEN_KEY)
    return null
  }

  return { token, claims }
}

export function writeSession(token: string): Session {
  localStorage.setItem(TOKEN_KEY, token)

  const claims = decodeToken(token)

  if (!claims) {
    throw new Error('The issued token could not be decoded.')
  }

  return { token, claims }
}

export function clearSession(): void {
  localStorage.removeItem(TOKEN_KEY)
}

export function readToken(): string | null {
  return readSession()?.token ?? null
}
