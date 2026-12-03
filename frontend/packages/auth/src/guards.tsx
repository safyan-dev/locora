import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './AuthProvider'
import { Roles } from './roles'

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

interface RequireStaffProps {
  loginPath: string
  roles?: readonly string[]
}

const DEFAULT_STAFF_ROLES: readonly string[] = [Roles.Admin, Roles.Merchant, Roles.Courier]

/** Gate for staff-only apps: an authenticated session still needs a staff role, so
 * customer accounts can never enter the console (they are sent back to the login page). */
export function RequireStaff({ loginPath, roles = DEFAULT_STAFF_ROLES }: RequireStaffProps) {
  const { isAuthenticated, hasRole } = useAuth()
  const location = useLocation()

  if (!isAuthenticated) {
    return <Navigate to={loginPath} replace state={{ from: location.pathname }} />
  }

  if (!hasRole(roles)) {
    return <Navigate to={loginPath} replace />
  }

  return <Outlet />
}
