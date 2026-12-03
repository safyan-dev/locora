import { Bell, ChevronDown, Menu, Settings, LogOut, UserRound } from 'lucide-react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAuth, Roles } from '@locora/auth'
import { formatDateTime } from '@locora/utils'
import {
  Button,
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
  ThemeToggle,
} from '@locora/ui'
import { routes } from '@/app/router/routes'
import { useAdminOrderFeed, useMerchantOrderFeed } from '@/features/orders/hooks/useMerchantOrderFeed'

const sectionLabels: Array<{ prefix: string; group: string; page: string }> = [
  { prefix: '/merchants/', group: 'Merchants & Stores', page: 'Merchant' },
  { prefix: '/merchants', group: 'Merchants & Stores', page: 'Merchants' },
  { prefix: '/stores/', group: 'Merchants & Stores', page: 'Store' },
  { prefix: '/catalog', group: 'Catalog', page: 'Catalog' },
  { prefix: '/orders/', group: 'Orders', page: 'Order' },
  { prefix: '/orders', group: 'Orders', page: 'Orders' },
  { prefix: '/deliveries/', group: 'Couriers & Deliveries', page: 'Delivery' },
  { prefix: '/courier', group: 'Couriers & Deliveries', page: 'Courier' },
  { prefix: '/settings', group: 'Settings', page: 'Settings' },
]

function useBreadcrumbs() {
  const { pathname } = useLocation()

  if (pathname === '/') {
    return [{ group: 'Overview', page: 'Dashboard' }]
  }

  const match = sectionLabels.find((section) => pathname.startsWith(section.prefix))
  return match ? [{ group: match.group, page: match.page }] : [{ group: 'Locora', page: 'Admin' }]
}

interface AdminHeaderProps {
  onOpenMobileNav: () => void
}

export function AdminHeader({ onOpenMobileNav }: AdminHeaderProps) {
  const { subject, roles, signOut } = useAuth()
  const navigate = useNavigate()
  const breadcrumbs = useBreadcrumbs()

  return (
    <header className="sticky top-0 z-20 flex h-14 shrink-0 items-center gap-3 border-b border-border bg-card/95 px-4 backdrop-blur sm:px-6">
      <Button
        size="icon"
        variant="ghost"
        className="md:hidden"
        onClick={onOpenMobileNav}
        aria-label="Open navigation"
      >
        <Menu className="size-5" />
      </Button>

      <nav aria-label="Breadcrumb" className="min-w-0">
        <ol className="flex items-center gap-1.5 text-sm">
          {breadcrumbs.map((crumb, index) => (
            <li key={crumb.page} className="flex items-center gap-1.5">
              {index > 0 ? <span className="text-muted-foreground/60">/</span> : null}
              <span
                className={
                  index === breadcrumbs.length - 1 ? 'font-medium' : 'text-muted-foreground'
                }
              >
                {index === 0 && breadcrumbs.length > 1 ? crumb.group : crumb.page}
              </span>
            </li>
          ))}
        </ol>
      </nav>

      <div className="ml-auto flex items-center gap-1">
        <ThemeToggle />

        <HeaderBell />

        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button
              variant="ghost"
              className="gap-2 rounded-full py-1 pl-1 pr-2 text-sm"
              aria-label="Account menu"
            >
              <span className="flex size-8 items-center justify-center rounded-pill border border-border bg-muted text-xs font-semibold">
                {subject ? subject.slice(0, 2).toUpperCase() : <UserRound className="size-4" />}
              </span>
              <span className="hidden max-w-28 truncate font-medium sm:block">
                {roles[0] ? roles[0][0]?.toUpperCase() + roles[0].slice(1) : 'Account'}
              </span>
              <ChevronDown className="hidden size-3.5 text-muted-foreground sm:block" aria-hidden />
            </Button>
          </DropdownMenuTrigger>

          <DropdownMenuContent align="end" className="w-56">
            <DropdownMenuLabel>
              <span className="block truncate font-medium">{subject ?? 'Signed out'}</span>
              <span className="block text-xs font-normal text-muted-foreground">
                {roles.join(', ') || 'No role'}
              </span>
            </DropdownMenuLabel>
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={() => void navigate(routes.settings)}>
              <Settings className="size-4" />
              Settings
            </DropdownMenuItem>
            <DropdownMenuSeparator />
            <DropdownMenuItem
              onClick={() => {
                signOut()
                void navigate(routes.login)
              }}
            >
              <LogOut className="size-4" />
              Sign out
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </div>
    </header>
  )
}

/** Pending-order bell: admins see the platform feed, merchants their stores', couriers none. */
function HeaderBell() {
  const { hasRole } = useAuth()

  // Both feeds self-disable outside their role, so the hook order never depends on data.
  const adminFeed = useAdminOrderFeed()
  const merchantFeed = useMerchantOrderFeed()

  if (hasRole([Roles.Admin])) {
    return <BellMenu feed={adminFeed} />
  }

  if (hasRole([Roles.Merchant])) {
    return <BellMenu feed={merchantFeed} />
  }

  return null
}

function BellMenu({
  feed,
}: {
  feed: { pending: Array<{ id: string; orderNumber: string; createdAt: string }>; error: unknown }
}) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button size="icon" variant="ghost" className="relative" aria-label="Notifications">
          <Bell className="size-5" />
          {feed.pending.length > 0 ? (
            <span className="absolute right-1.5 top-1.5 flex size-4 items-center justify-center rounded-pill bg-primary text-2xs font-semibold text-primary-foreground">
              {feed.pending.length > 9 ? '9+' : feed.pending.length}
            </span>
          ) : null}
        </Button>
      </DropdownMenuTrigger>

      <DropdownMenuContent align="end" className="w-80">
        <DropdownMenuLabel>Orders awaiting confirmation</DropdownMenuLabel>
        <DropdownMenuSeparator />

        {feed.error ? (
          <p className="px-2 py-3 text-sm text-muted-foreground">
            The order feed is unavailable right now.
          </p>
        ) : feed.pending.length === 0 ? (
          <p className="px-2 py-3 text-sm text-muted-foreground">
            Nothing needs attention. New orders appear here.
          </p>
        ) : (
          feed.pending.slice(0, 5).map((order) => (
            <DropdownMenuItem key={order.id} asChild>
              <Link to={`/orders/${order.id}`} className="flex flex-col items-start gap-0.5">
                <span className="font-medium">{order.orderNumber}</span>
                <span className="text-xs text-muted-foreground">
                  {formatDateTime(order.createdAt)}
                </span>
              </Link>
            </DropdownMenuItem>
          ))
        )}

        {feed.pending.length > 5 ? (
          <>
            <DropdownMenuSeparator />
            <DropdownMenuItem asChild>
              <Link to={routes.orders}>View all orders</Link>
            </DropdownMenuItem>
          </>
        ) : null}
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
