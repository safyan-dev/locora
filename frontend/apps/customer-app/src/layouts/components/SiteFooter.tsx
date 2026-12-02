import { Link } from 'react-router-dom'
import { BrandLockup } from '@locora/ui'
import { routes } from '@/app/router/routes'

const columns = [
  {
    heading: 'Shop',
    links: [
      { label: 'All merchants', to: routes.merchants },
      { label: 'Restaurants', to: `${routes.merchants}?type=1` },
      { label: 'Groceries', to: `${routes.merchants}?type=2` },
      { label: 'Pharmacies', to: `${routes.merchants}?type=3` },
    ],
  },
  {
    heading: 'Your account',
    links: [
      { label: 'Your cart', to: routes.cart },
      { label: 'Your orders', to: routes.orders },
      { label: 'Sign in', to: routes.login },
    ],
  },
  {
    heading: 'Orders',
    links: [
      { label: 'Checkout', to: routes.checkout },
      { label: 'Track a delivery', to: routes.orders },
      { label: 'Order history', to: routes.orders },
    ],
  },
] as const

/**
 * Sitemap footer. Deliberately the one inverted plane in the product, so it reads as a document
 * boundary rather than another card in the page body.
 */
export function SiteFooter() {
  return (
    <footer className="mt-16 bg-inverse text-inverse-foreground">
      <div className="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8 lg:py-16">
        <div className="grid gap-10 sm:grid-cols-2 lg:grid-cols-[1.4fr_repeat(3,1fr)]">
          <div className="max-w-sm space-y-3">
            <Link to={routes.home} aria-label="Locora home">
              <BrandLockup title="Locora" />
            </Link>
            <p className="text-sm text-inverse-muted">
              Order from local restaurants, grocers and pharmacies. Every order is prepared by the
              store and delivered by a local courier.
            </p>
          </div>

          {columns.map((column) => (
            <nav key={column.heading} aria-label={column.heading}>
              <h2 className="text-xs font-semibold uppercase tracking-wider text-inverse-muted">
                {column.heading}
              </h2>
              <ul className="mt-4 space-y-2.5">
                {column.links.map((link) => (
                  <li key={link.label}>
                    <Link
                      to={link.to}
                      className="text-sm text-inverse-foreground/90 transition-colors hover:text-primary-foreground hover:underline"
                    >
                      {link.label}
                    </Link>
                  </li>
                ))}
              </ul>
            </nav>
          ))}
        </div>

        <div className="mt-12 flex flex-col gap-2 border-t border-inverse-border pt-6 text-xs text-inverse-muted sm:flex-row sm:items-center sm:justify-between">
          <p>Locora — local commerce platform</p>
          <p>Restaurants · Grocery · Pharmacy</p>
        </div>
      </div>
    </footer>
  )
}
