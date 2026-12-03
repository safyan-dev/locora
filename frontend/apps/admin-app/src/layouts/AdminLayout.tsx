import { useState } from 'react'
import { Outlet } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import { useRouteTitle } from '@/lib/pageTitle'
import { AdminHeader } from './components/AdminHeader'
import { AdminSidebar } from './components/AdminSidebar'
import { adminNavItems } from './components/adminNav'

/** Operations console shell: grouped sidebar, contextual header, scrollable content area. */
export function AdminLayout() {
  const { hasRole } = useAuth()
  const [collapsed, setCollapsed] = useState(false)
  const [mobileOpen, setMobileOpen] = useState(false)
  useRouteTitle()

  // Three console roles: admins see everything, merchants their store operations, couriers
  // their deliveries. The API enforces the same rules.
  const items = adminNavItems.filter((item) => item.roles.some((role) => hasRole([role])))

  return (
    <div className="flex min-h-screen bg-background">
      <AdminSidebar
        items={items}
        collapsed={collapsed}
        onToggleCollapsed={() => setCollapsed((value) => !value)}
        mobileOpen={mobileOpen}
        onCloseMobile={() => setMobileOpen(false)}
      />

      <div className="flex min-w-0 flex-1 flex-col">
        <AdminHeader onOpenMobileNav={() => setMobileOpen(true)} />

        <main className="flex-1 overflow-y-auto">
          <div className="mx-auto w-full max-w-7xl space-y-6 p-4 sm:p-6 lg:p-8">
            <Outlet />
          </div>
        </main>
      </div>
    </div>
  )
}
