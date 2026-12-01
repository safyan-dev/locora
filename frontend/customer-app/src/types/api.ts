export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  traceId?: string
  code?: string
  errors?: Record<string, string[]>
}

export interface ApiError {
  status: number
  code: string
  message: string
  details?: Record<string, string[]>
}

export interface HealthResponse {
  status: 'Healthy' | 'Degraded' | 'Unhealthy'
}
