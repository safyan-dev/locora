export interface DevTokenRequest {
  subject: string
  roles: string[]
  expiresInMinutes?: number
}

export interface DevTokenResponse {
  accessToken: string
  tokenType: string
  expiresInSeconds: number
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  password: string
  displayName?: string
  /** One of customer | merchant | courier | admin. Defaults to customer server-side. */
  role?: string
}

/** Sign-up and sign-in share this response: the caller is signed in on success. */
export interface AuthResponse {
  accessToken: string
  tokenType: string
  expiresInSeconds: number
  userId: string
  email: string
  roles: string[]
}

/** Decoded (not verified) JWT payload, used only for UI affordances. */
export interface SessionClaims {
  sub: string
  role: string[]
  exp: number
}
