import type { LucideIcon } from 'lucide-react'
import { ChevronsLeft, ChevronsRight, X } from 'lucide-react'
import { NavLink } from 'react-router-dom'
import { cn } from '@locora/utils'
import { Button } from './button'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  end?: boolean | undefined
}

interface SidebarProps {
  items: readonly NavItem[]
  brand: string
  collapsed: boolean
  onToggleCollapsed: () => void
  mobileOpen: boolean
  onCloseMobile: () => void
}

export function Sidebar({
  items,
  brand,
  collapsed,
  onToggleCollapsed,
  mobileOpen,
  onCloseMobile,
}: SidebarProps) {
  return (
    <>
      {/* Mobile drawer */}
      {mobileOpen ? (
        <div className="fixed inset-0 z-40 md:hidden">
          <div className="absolute inset-0 bg-black/40" onClick={onCloseMobile} />
          <aside className="absolute inset-y-0 left-0 w-64 border-r border-border bg-card p-4">
            <div className="mb-6 flex items-center justify-between">
              <span className="text-sm font-semibold">{brand}</span>
              <Button size="icon" variant="ghost" onClick={onCloseMobile} aria-label="Close menu">
                <X className="size-4" />
              </Button>
            </div>
            <SidebarNav items={items} collapsed={false} onNavigate={onCloseMobile} />
          </aside>
        </div>
      ) : null}

      {/* Desktop rail */}
      <aside
        className={cn(
          'hidden shrink-0 border-r border-border bg-card transition-[width] duration-200 md:flex md:flex-col',
          collapsed ? 'w-16' : 'w-60',
        )}
      >
        <div className={cn('flex h-14 items-center border-b border-border px-4', collapsed && 'justify-center')}>
          <span className={cn('truncate text-sm font-semibold tracking-tight', collapsed && 'sr-only')}>
            {brand}
          </span>
        </div>

        <div className="flex-1 overflow-y-auto p-3">
          <SidebarNav items={items} collapsed={collapsed} />
        </div>

        <div className="border-t border-border p-2">
          <Button
            size="sm"
            variant="ghost"
            className="w-full justify-center"
            onClick={onToggleCollapsed}
            aria-label={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}
          >
            {collapsed ? <ChevronsRight className="size-4" /> : <ChevronsLeft className="size-4" />}
          </Button>
        </div>
      </aside>
    </>
  )
}

interface SidebarNavProps {
  items: readonly NavItem[]
  collapsed: boolean
  onNavigate?: () => void
}

function SidebarNav({ items, collapsed, onNavigate }: SidebarNavProps) {
  return (
    <nav className="flex flex-col gap-1">
      {items.map((item) => (
        <NavLink
          key={item.to}
          to={item.to}
          end={item.end ?? false}
          onClick={onNavigate}
          className={({ isActive }) =>
            cn(
              'flex items-center gap-2.5 rounded-md px-3 py-2 text-sm font-medium text-muted-foreground transition-colors',
              'hover:bg-muted hover:text-foreground',
              isActive && 'bg-primary/10 text-primary',
              collapsed && 'justify-center px-0',
            )
          }
          title={collapsed ? item.label : undefined}
        >
          <item.icon className="size-4 shrink-0" />
          <span className={cn('truncate', collapsed && 'sr-only')}>{item.label}</span>
        </NavLink>
      ))}
    </nav>
  )
}
