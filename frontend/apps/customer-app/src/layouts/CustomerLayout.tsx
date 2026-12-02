import { ShoppingCart, Store, ClipboardList, LogOut, UserRound } from 'lucide-react'
import { useNavigate, NavLink } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import { Button, DashboardLayout } from '@locora/ui'
import { routes } from '@/app/router/routes'

const navItems = [
  { label: 'Merchants', to: routes.merchants, icon: Store },
  { label: 'Cart', to: routes.cart, icon: ShoppingCart },
  { label: 'My orders', to: routes.orders, icon: ClipboardList },
] as const

export function CustomerLayout() {
  const { isAuthenticated, subject, roles, signOut } = useAuth()
  const navigate = useNavigate()

  return (
    <DashboardLayout
      brand="Locora"
      items={navItems}
      headerLeft={
        <NavLink to={routes.home} className="text-sm font-medium text-muted-foreground hover:text-foreground">
          Order from local stores
        </NavLink>
      }
      headerRight={
        isAuthenticated ? (
          <>
            <div className="hidden items-center gap-2 text-sm text-muted-foreground sm:flex">
              <UserRound className="size-4" />
              <span className="max-w-32 truncate">{subject}</span>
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
        ) : (
          <Button size="sm" onClick={() => void navigate(routes.login)}>
            Sign in
          </Button>
        )
      }
    />
  )
}
