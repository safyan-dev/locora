import type { AuthResponse, LoginRequest, RegisterRequest } from '@locora/types'
import { post } from '@/lib/http'

/** Credential sign-in against the Identity service. */
export function loginWithCredentials(request: LoginRequest): Promise<AuthResponse> {
  return post<AuthResponse, LoginRequest>('/api/identity/auth/login', request)
}

/** Creates a customer account and signs the caller in. */
export function registerAccount(request: RegisterRequest): Promise<AuthResponse> {
  return post<AuthResponse, RegisterRequest>('/api/identity/auth/register', request)
}
