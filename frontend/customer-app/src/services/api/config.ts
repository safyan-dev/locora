const DEFAULT_BASE_URL = 'http://localhost:5020'

function resolveBaseUrl(): string {
  const configured: unknown = import.meta.env.VITE_API_BASE_URL

  if (typeof configured === 'string' && configured.trim().length > 0) {
    return configured
  }

  return DEFAULT_BASE_URL
}

export const apiConfig = {
  baseUrl: resolveBaseUrl(),
  timeoutMs: 15_000,
  correlationIdHeader: 'X-Correlation-Id',
} as const
