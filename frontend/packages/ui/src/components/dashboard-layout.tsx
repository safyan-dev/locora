import { useEffect, useState } from 'react'
import { Outlet } from 'react-router-dom'
import { cn } from '@locora/utils'
import { Header } from './header'
import { Sidebar, type NavItem } from './sidebar'

interface DashboardLayoutProps {
  brand: string
  items: readonly NavItem[]
  headerLeft?: React.ReactNode
  headerRight?: React.ReactNode
  className?: string | undefined
}

/**
 * Application shell: persistent sidebar on desktop, drawer on mobile, sticky header.
 */
export function DashboardLayout({ brand, items, headerLeft, headerRight, className }: DashboardLayoutProps) {
  const [collapsed, setCollapsed] = useState(false)
  const [mobileOpen, setMobileOpen] = useState(false)

  // Close the drawer when the viewport grows past the mobile breakpoint.
  useEffect(() => {
    const media = window.matchMedia('(min-width: 768px)')
    const onChange = () => {
      if (media.matches) {
        setMobileOpen(false)
      }
    }

    media.addEventListener('change', onChange)
    return () => media.removeEventListener('change', onChange)
  }, [])

  return (
    <div className={cn('flex min-h-screen bg-background', className)}>
      <Sidebar
        items={items}
        brand={brand}
        collapsed={collapsed}
        onToggleCollapsed={() => setCollapsed((value) => !value)}
        mobileOpen={mobileOpen}
        onCloseMobile={() => setMobileOpen(false)}
      />

      <div className="flex min-w-0 flex-1 flex-col">
        <Header
          onOpenMobileNav={() => setMobileOpen(true)}
          left={headerLeft}
          right={headerRight}
        />

        <main className="flex-1 overflow-y-auto p-4 sm:p-6">
          <div className="mx-auto w-full max-w-6xl space-y-6">
            <Outlet />
          </div>
        </main>
      </div>
    </div>
  )
}
