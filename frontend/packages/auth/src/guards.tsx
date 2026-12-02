import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './AuthProvider'

interface RequireAuthProps {
  loginPath: string
}

/** Redirects to the login route when there is no valid session. */
export function RequireAuth({ loginPath }: RequireAuthProps) {
  const { isAuthenticated } = useAuth()
  const location = useLocation()

  if (!isAuthenticated) {
    return <Navigate to={loginPath} replace state={{ from: location.pathname }} />
  }

  return <Outlet />
}

interface RequireRoleProps {
  roles: readonly string[]
  fallbackPath?: string
}

/** Allows only the listed roles; everyone else is sent to the fallback route. */
export function RequireRole({ roles, fallbackPath = '/' }: RequireRoleProps) {
  const { hasRole } = useAuth()

  if (!hasRole(roles)) {
    return <Navigate to={fallbackPath} replace />
  }

  return <Outlet />
}
