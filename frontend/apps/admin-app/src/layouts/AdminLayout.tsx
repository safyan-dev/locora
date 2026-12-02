import {
  Bike,
  ClipboardList,
  LayoutDashboard,
  LogOut,
  Store,
  Tags,
  UserRound,
} from 'lucide-react'
import { NavLink, useNavigate } from 'react-router-dom'
import { useAuth, Roles } from '@locora/auth'
import { Button, DashboardLayout, type NavItem } from '@locora/ui'
import { routes } from '@/app/router/routes'

export function AdminLayout() {
  const { hasRole, subject, roles, signOut } = useAuth()
  const navigate = useNavigate()

  const items: NavItem[] = [
    { label: 'Dashboard', to: routes.dashboard, icon: LayoutDashboard, end: true },
  ]

  // Merchant areas need the merchant role; the API rejects other roles anyway.
  if (hasRole([Roles.Merchant, Roles.Admin])) {
    items.push({ label: 'Merchants', to: routes.merchants, icon: Store })
    items.push({ label: 'Orders', to: routes.orders, icon: ClipboardList })
  }

  if (hasRole([Roles.Courier, Roles.Admin])) {
    items.push({ label: 'Courier', to: routes.courier, icon: Bike })
  }

  items.push({ label: 'Catalog', to: routes.catalog, icon: Tags, end: true })

  return (
    <DashboardLayout
      brand="Locora Admin"
      items={items}
      headerLeft={
        <NavLink to={routes.dashboard} className="text-sm font-medium text-muted-foreground hover:text-foreground">
          Operations console
        </NavLink>
      }
      headerRight={
        <>
          <div className="hidden items-center gap-2 text-sm text-muted-foreground sm:flex">
            <UserRound className="size-4" />
            <span className="max-w-32 truncate">{subject ?? 'Signed out'}</span>
            {roles.length > 0 ? <span className="text-xs">({roles.join(', ')})</span> : null}
          </div>
          <Button
            size="sm"
            variant="outline"
            onClick={() => {
              signOut()
              void navigate(routes.login)
            }}
          >
            <LogOut className="size-4" />
            Sign out
          </Button>
        </>
      }
    />
  )
}
