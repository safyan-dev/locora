import type { AuthResponse, LoginRequest, PagedResult } from '@locora/types'
import { api } from './api'

/** Credential sign-in against the Identity service. */
export async function loginWithCredentials(request: LoginRequest): Promise<AuthResponse> {
  const response = await api.post<AuthResponse>('/api/identity/auth/login', request)
  return response.data
}

export async function getOne<T>(url: string): Promise<T> {
  const response = await api.get<T>(url)
  return response.data
}

export async function getPaged<T>(
  url: string,
  params: { page?: number; pageSize?: number } = {},
): Promise<PagedResult<T>> {
  const response = await api.get<PagedResult<T>>(url, {
    params: { page: params.page ?? 1, pageSize: params.pageSize ?? 20 },
  })

  return response.data
}

export async function post<TResponse, TBody>(url: string, body: TBody): Promise<TResponse> {
  const response = await api.post<TResponse>(url, body)
  return response.data
}

export async function put<TResponse, TBody>(url: string, body: TBody): Promise<TResponse> {
  const response = await api.put<TResponse>(url, body)
  return response.data
}

export async function patch<TResponse, TBody = undefined>(
  url: string,
  body?: TBody,
): Promise<TResponse> {
  const response = await api.patch<TResponse>(url, body)
  return response.data
}

export async function remove<TResponse>(url: string): Promise<TResponse> {
  const response = await api.delete<TResponse>(url)
  return response.data
}
