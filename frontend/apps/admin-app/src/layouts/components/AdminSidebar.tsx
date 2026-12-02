import { useState } from 'react'
import { ChevronsLeft, ChevronsRight, HelpCircle, LogOut } from 'lucide-react'
import { NavLink, useNavigate } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import {
  BrandLockup,
  Button,
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
  Drawer,
} from '@locora/ui'
import { cn } from '@locora/utils'
import { routes } from '@/app/router/routes'
import type { NavItem } from './adminNav'

function NavItems({
  items,
  collapsed,
  onNavigate,
}: {
  items: NavItem[]
  collapsed: boolean
  onNavigate?: () => void
}) {
  return (
    <nav aria-label="Main">
      <ul className="space-y-1">
        {items.map((item) => (
          <li key={item.to}>
            <NavLink
              to={item.to}
              end={item.end ?? false}
              onClick={onNavigate}
              title={collapsed ? item.label : undefined}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-3 rounded-control px-3 py-2 text-sm transition-colors focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-ring',
                  collapsed && 'justify-center px-2',
                  isActive
                    ? 'bg-primary-subtle font-medium text-primary'
                    : 'text-muted-foreground hover:bg-muted hover:text-foreground',
                )
              }
            >
              <item.icon className="size-4 shrink-0" aria-hidden />
              <span className={cn('truncate', collapsed && 'sr-only')}>{item.label}</span>
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  )
}

function HelpSupportDialog({ collapsed }: { collapsed: boolean }) {
  const [open, setOpen] = useState(false)

  return (
    <>
      <Button
        type="button"
        variant="ghost"
        onClick={() => setOpen(true)}
        title={collapsed ? 'Help & Support' : undefined}
        className={cn(
          'w-full justify-start gap-3 px-3 text-sm text-muted-foreground hover:bg-muted hover:text-foreground',
          collapsed && 'justify-center px-2',
        )}
      >
        <HelpCircle className="size-4 shrink-0" aria-hidden />
        <span className={cn('truncate', collapsed && 'sr-only')}>Help &amp; Support</span>
      </Button>

      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Help &amp; support</DialogTitle>
            <DialogDescription>
              A quick guide to what this console does and what your role allows.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-3 text-sm">
            <div>
              <p className="font-medium">Merchant areas</p>
              <p className="text-muted-foreground">
                Merchants &amp; Stores, Catalog and Orders are available to the merchant role.
                They cover store details, products and the order lifecycle.
              </p>
            </div>
            <div>
              <p className="font-medium">Courier areas</p>
              <p className="text-muted-foreground">
                Couriers &amp; Deliveries lets a courier register, set availability and move
                assigned deliveries from pickup to delivery.
              </p>
            </div>
            <div>
              <p className="font-medium">Permissions</p>
              <p className="text-muted-foreground">
                The services decide what you can read and change. This console mirrors those
                rules and never grants more than the API allows.
              </p>
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>
              Close
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  )
}

function SignOutButton({ collapsed }: { collapsed: boolean }) {
  const { signOut } = useAuth()
  const navigate = useNavigate()

  return (
    <Button
      type="button"
      variant="ghost"
      onClick={() => {
        signOut()
        void navigate(routes.login)
      }}
      title={collapsed ? 'Sign out' : undefined}
      className={cn(
        'w-full justify-start gap-3 px-3 text-sm text-muted-foreground hover:bg-muted hover:text-foreground',
        collapsed && 'justify-center px-2',
      )}
    >
      <LogOut className="size-4 shrink-0" aria-hidden />
      <span className={cn('truncate', collapsed && 'sr-only')}>Sign out</span>
    </Button>
  )
}

function Brand({ collapsed }: { collapsed: boolean }) {
  return (
    <div className={cn('flex items-center gap-2.5 px-3', collapsed && 'justify-center px-2')}>
      <BrandLockup title={collapsed ? undefined : 'Locora'} />
    </div>
  )
}

interface AdminSidebarProps {
  items: NavItem[]
  collapsed: boolean
  onToggleCollapsed: () => void
  mobileOpen: boolean
  onCloseMobile: () => void
}

export function AdminSidebar({
  items,
  collapsed,
  onToggleCollapsed,
  mobileOpen,
  onCloseMobile,
}: AdminSidebarProps) {
  return (
    <>
      <Drawer
        open={mobileOpen}
        onOpenChange={(open) => (open ? undefined : onCloseMobile())}
        title="Locora Admin"
        side="left"
      >
        <div className="px-1 pb-4 pt-1">
          <Brand collapsed={false} />
        </div>
        <NavItems items={items} collapsed={false} onNavigate={onCloseMobile} />
        <div className="mt-4 space-y-1 border-t border-border pt-3">
          <HelpSupportDialog collapsed={false} />
          <SignOutButton collapsed={false} />
        </div>
      </Drawer>

      <aside
        className={cn(
          'hidden shrink-0 flex-col border-r border-border bg-card transition-[width] duration-200 md:flex',
          collapsed ? 'w-16' : 'w-60',
        )}
      >
        <div
          className={cn(
            'flex h-16 items-center border-b border-border',
            collapsed ? 'justify-center px-2' : 'justify-between px-1',
          )}
        >
          <Brand collapsed={collapsed} />
          {!collapsed ? (
            <button
              type="button"
              onClick={onToggleCollapsed}
              className="mr-2 rounded-md p-1.5 text-muted-foreground transition-colors hover:bg-muted hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
              aria-label="Collapse sidebar"
            >
              <ChevronsLeft className="size-4" />
            </button>
          ) : null}
        </div>

        <div className="min-h-0 flex-1 overflow-y-auto px-2 py-4">
          <NavItems items={items} collapsed={collapsed} />
        </div>

        <div className="space-y-1 border-t border-border p-2">
          {collapsed ? (
            <button
              type="button"
              onClick={onToggleCollapsed}
              className="flex w-full items-center justify-center rounded-control px-2 py-2 text-muted-foreground transition-colors hover:bg-muted hover:text-foreground"
              aria-label="Expand sidebar"
            >
              <ChevronsRight className="size-4" />
            </button>
          ) : null}
          <HelpSupportDialog collapsed={collapsed} />
          <SignOutButton collapsed={collapsed} />
        </div>
      </aside>
    </>
  )
}
