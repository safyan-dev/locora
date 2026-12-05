import { useEffect, useState } from 'react'
import { ArrowLeft, Menu, ShoppingCart } from 'lucide-react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '@locora/auth'
import { Button, BrandLockup, BrandMark, Drawer, ThemeToggle } from '@locora/ui'
import { cn } from '@locora/utils'
import { routes } from '@/app/router/routes'
import { useCart } from '@/features/orders/hooks/useOrders'
import { useRouteTitle } from '@/lib/pageTitle'
import { AccountMenu } from './components/AccountMenu'
import { HeaderSearch } from './components/HeaderSearch'
import { LocationPicker } from './components/LocationPicker'
import { SiteFooter } from './components/SiteFooter'

/** Storefront shell: sticky header with search, category rail, full-width content, footer. */
export function CustomerLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const [searchOpen, setSearchOpen] = useState(false)
  const location = useLocation()
  const navigate = useNavigate()
  const { isAuthenticated, signOut } = useAuth()
  const cart = useCart()
  const itemCount = cart.data?.items.reduce((total, item) => total + item.quantity, 0) ?? 0
  useRouteTitle()

  // While the search layer is up the page cannot scroll, so the dimmed content stays still.
  useEffect(() => {
    if (!searchOpen) {
      return
    }

    const previous = document.body.style.overflow
    document.body.style.overflow = 'hidden'

    return () => {
      document.body.style.overflow = previous
    }
  }, [searchOpen])

  // Checkout is a focused flow: slim header, no category rail or footer.
  const focused = location.pathname === routes.checkout

  if (focused) {
    return (
      <div className="flex min-h-screen flex-col bg-background">
        <header className="border-b border-border bg-card">
          <div className="mx-auto flex h-14 max-w-5xl items-center gap-3 px-4 sm:px-6">
            <Button
              size="icon"
              variant="ghost"
              onClick={() => void navigate(routes.cart)}
              aria-label="Back to cart"
            >
              <ArrowLeft className="size-5" />
            </Button>
            <p className="text-base font-semibold tracking-tight">Checkout</p>
            <Link to={routes.home} aria-label="Locora home" className="ml-auto">
              <BrandLockup title="Locora" className="hidden sm:flex" />
              <span
                aria-hidden
                className="flex size-8 items-center justify-center rounded-control bg-primary text-primary-foreground sm:hidden"
              >
                <BrandMark />
              </span>
            </Link>
          </div>
        </header>

        <main className="flex-1">
          <div className="mx-auto w-full max-w-5xl px-4 py-6 sm:px-6">
            <Outlet />
          </div>
        </main>
      </div>
    )
  }

  const navLinks = [
    { to: routes.restaurants, label: 'Restaurants' },
    { to: routes.grocery, label: 'Grocery' },
    { to: routes.pharmacy, label: 'Pharmacy' },
    { to: routes.search, label: 'Search' },
    { to: routes.cart, label: 'Cart' },
    { to: routes.orders, label: 'My orders' },
  ]

  return (
    <div className="flex min-h-screen flex-col bg-background">
      <header className="sticky top-0 z-30 border-b border-border bg-card">
        {/* Logo left · location left · search centre · account and cart right. */}
        <div className="mx-auto grid h-16 max-w-7xl grid-cols-[auto_1fr_auto] items-center gap-3 px-4 sm:px-6 lg:gap-6 lg:px-8">
          <div className="flex min-w-0 items-center gap-1">
            <Button
              size="icon"
              variant="ghost"
              className="md:hidden"
              onClick={() => setMenuOpen(true)}
              aria-label="Open menu"
            >
              <Menu className="size-5" />
            </Button>

            <Link
              to={routes.home}
              aria-label="Locora home"
              className="flex shrink-0 items-center gap-2 text-lg font-bold tracking-tight"
            >
              <span
                aria-hidden
                className="flex size-8 items-center justify-center rounded-control bg-primary text-primary-foreground"
              >
                <BrandMark />
              </span>
              <span className="hidden sm:inline">Locora</span>
            </Link>

            <span aria-hidden className="mx-1 hidden h-6 w-px bg-border sm:block" />

            <LocationPicker variant="compact" />
          </div>

          <div className="hidden min-w-0 md:block">
            <HeaderSearch open={searchOpen} onOpenChange={setSearchOpen} />
          </div>

          <div className="flex items-center gap-0.5 sm:gap-1">
            <ThemeToggle className="mr-1 hidden sm:inline-flex" />
            <AccountMenu />

            <Button size="icon" variant="ghost" asChild className="relative">
              <Link
                to={routes.cart}
                aria-label={
                  itemCount > 0 ? `Cart, ${itemCount} item${itemCount === 1 ? '' : 's'}` : 'Cart'
                }
              >
                <ShoppingCart className="size-5" />
                {itemCount > 0 ? (
                  <span className="absolute -right-0.5 -top-0.5 flex h-4 min-w-4 items-center justify-center rounded-pill bg-primary px-1 text-2xs font-semibold text-primary-foreground">
                    {itemCount}
                  </span>
                ) : null}
              </Link>
            </Button>
          </div>
        </div>

        {/* Search drops onto its own row on small screens. */}
        <div className="mx-auto max-w-7xl px-4 pb-3 md:hidden">
          <HeaderSearch open={searchOpen} onOpenChange={setSearchOpen} />
        </div>
      </header>

      {/* Search scrim: under the sticky header (z-30), so the navbar itself stays undimmed. */}
      {searchOpen ? (
        <div aria-hidden className="fixed inset-0 z-20 bg-black/40 backdrop-blur-[1px]" />
      ) : null}

      <main className="flex-1">
        <div className="mx-auto w-full max-w-7xl px-4 py-6 sm:px-6 lg:px-8 lg:py-8">
          <Outlet />
        </div>
      </main>

      <SiteFooter />

      <Drawer open={menuOpen} onOpenChange={setMenuOpen} title="Menu" hideTitle>
        <nav aria-label="Main" className="space-y-1">
          {navLinks.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              onClick={() => setMenuOpen(false)}
              className={({ isActive }) =>
                cn(
                  'block rounded-md px-3 py-2 text-sm transition-colors',
                  isActive
                    ? 'bg-muted font-medium text-foreground'
                    : 'text-muted-foreground hover:bg-muted hover:text-foreground',
                )
              }
            >
              {link.label}
            </NavLink>
          ))}
        </nav>

        <div className="mt-4 flex items-center justify-between gap-3 border-t border-border pt-4">
          <span className="text-sm text-muted-foreground">Theme</span>
          <ThemeToggle />
        </div>

        <div className="mt-4 border-t border-border pt-4">
          {isAuthenticated ? (
            <Button
              variant="outline"
              className="w-full"
              onClick={() => {
                signOut()
                setMenuOpen(false)
              }}
            >
              Sign out
            </Button>
          ) : (
            <Button asChild className="w-full">
              <Link to={routes.login} onClick={() => setMenuOpen(false)}>
                Sign in
              </Link>
            </Button>
          )}
        </div>
      </Drawer>
    </div>
  )
}
