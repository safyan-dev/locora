import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import { routes } from '@/app/router/routes'

function titleFor(pathname: string): string {
  if (pathname === routes.dashboard) return 'Dashboard'
  if (pathname === routes.merchants) return 'Merchants & stores'
  if (pathname === routes.catalog) return 'Catalog'
  if (pathname === routes.orders) return 'Orders'
  if (pathname === routes.courier) return 'Couriers & deliveries'
  if (pathname === routes.settings) return 'Settings'
  if (pathname === routes.login) return 'Sign in'
  if (pathname.endsWith('/catalog')) return 'Catalog'
  if (pathname.endsWith('/orders')) return 'Store orders'
  if (pathname.startsWith('/merchants/')) return 'Merchant'
  if (pathname.startsWith('/stores/')) return 'Store'
  if (pathname.startsWith('/orders/')) return 'Order'
  if (pathname.startsWith('/deliveries/')) return 'Delivery'

  return 'Page not found'
}

/** Keeps the browser tab title in sync with the mounted route. */
export function useRouteTitle(): void {
  const { pathname } = useLocation()

  useEffect(() => {
    document.title = `${titleFor(pathname)} — Locora Admin`
  }, [pathname])
}
