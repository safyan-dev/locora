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

/** Decoded (not verified) JWT payload, used only for UI affordances. */
export interface SessionClaims {
  sub: string
  role: string[]
  exp: number
}
