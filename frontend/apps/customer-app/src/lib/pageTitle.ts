import { useEffect } from 'react'
import { useLocation } from 'react-router-dom'
import { routes } from '@/app/router/routes'

function titleFor(pathname: string): string {
  if (pathname === routes.home) return 'Locora — Local commerce'
  if (pathname === routes.restaurants) return 'Restaurants'
  if (pathname === routes.grocery) return 'Grocery'
  if (pathname === routes.pharmacy) return 'Pharmacy'
  if (pathname === routes.search) return 'Search'
  if (pathname === routes.merchants) return 'All sellers'
  if (pathname === routes.cart) return 'Your cart'
  if (pathname === routes.orders) return 'My orders'
  if (pathname === routes.checkout) return 'Checkout'
  if (pathname === routes.login) return 'Sign in'
  // Literal prefixes: route patterns like '/stores/:storeId' never match a real path.
  if (pathname.startsWith('/merchants/')) return 'Merchant'
  if (pathname.startsWith('/stores/')) return 'Store'
  if (pathname.startsWith('/products/')) return 'Product'
  if (pathname.startsWith('/orders/')) return 'Order'

  return 'Page not found'
}

/** Keeps the browser tab title in sync with the mounted route. */
export function useRouteTitle(): void {
  const { pathname } = useLocation()

  useEffect(() => {
    const title = titleFor(pathname)
    // The home route already carries the full brand title.
    document.title = title.includes('Locora') ? title : `${title} — Locora`
  }, [pathname])
}
